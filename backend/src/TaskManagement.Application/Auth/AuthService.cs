using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task LogoutAsync(LogoutRequest request, CancellationToken ct = default);
}

internal sealed class AuthService(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator,
    IValidator<LogoutRequest> logoutValidator) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidRefreshToken = "The refresh token is invalid or has expired.";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");

        var now = clock.GetUtcNow();
        var user = User.Create(request.FullName, email, now);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password));
        db.Users.Add(user);

        var response = IssueTokens(user, now);
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !passwordHasher.Verify(user, request.Password))
            throw new AuthenticationFailedException(InvalidCredentials);

        var response = IssueTokens(user, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);

        var now = clock.GetUtcNow();
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored?.User is null)
            throw new AuthenticationFailedException(InvalidRefreshToken);

        if (stored.IsRevoked)
        {
            // A rotated/revoked token was presented again: treat as theft and
            // revoke every active session of this user.
            await RevokeAllActiveTokensAsync(stored.UserId, now, ct);
            await db.SaveChangesAsync(ct);
            throw new AuthenticationFailedException(InvalidRefreshToken);
        }

        if (!stored.IsActive(now))
            throw new AuthenticationFailedException(InvalidRefreshToken);

        var response = IssueTokens(stored.User, now);
        stored.Revoke(now, replacedByTokenHash: tokenService.HashRefreshToken(response.RefreshToken));
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        await logoutValidator.ValidateAndThrowAsync(request, ct);

        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);

        // Logout is idempotent: an unknown or already revoked token is not an error.
        if (stored is null || stored.IsRevoked) return;

        stored.Revoke(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    private AuthResponse IssueTokens(User user, DateTimeOffset now)
    {
        var access = tokenService.CreateAccessToken(user);
        var rawRefresh = tokenService.GenerateRefreshToken();
        var refresh = RefreshToken.Issue(user.Id, tokenService.HashRefreshToken(rawRefresh), now, tokenService.RefreshTokenLifetime);
        db.RefreshTokens.Add(refresh);

        return new AuthResponse(
            access.Token,
            access.ExpiresAtUtc,
            rawRefresh,
            refresh.ExpiresAtUtc,
            new UserDto(user.Id, user.FullName, user.Email));
    }

    private async Task RevokeAllActiveTokensAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null && t.ExpiresAtUtc > now)
            .ToListAsync(ct);

        foreach (var token in active)
            token.Revoke(now);
    }
}

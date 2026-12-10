using FluentValidation;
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
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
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
        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("An account with this email already exists.");

        var now = clock.GetUtcNow();
        var user = User.Create(request.FullName, email, now);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password));
        users.Add(user);

        var response = IssueTokens(user, now);
        await unitOfWork.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        var user = await users.GetByEmailAsync(email, ct);
        if (user is null || !passwordHasher.Verify(user, request.Password))
            throw new AuthenticationFailedException(InvalidCredentials);

        var response = IssueTokens(user, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);

        var now = clock.GetUtcNow();
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await refreshTokens.GetByHashAsync(hash, ct);

        if (stored?.User is null)
            throw new AuthenticationFailedException(InvalidRefreshToken);

        if (stored.IsRevoked)
        {
            await RevokeAllActiveTokensAsync(stored.UserId, now, ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw new AuthenticationFailedException(InvalidRefreshToken);
        }

        if (!stored.IsActive(now))
            throw new AuthenticationFailedException(InvalidRefreshToken);

        var response = IssueTokens(stored.User, now);
        stored.Revoke(now, replacedByTokenHash: tokenService.HashRefreshToken(response.RefreshToken));
        await unitOfWork.SaveChangesAsync(ct);
        return response;
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        await logoutValidator.ValidateAndThrowAsync(request, ct);

        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await refreshTokens.GetByHashAsync(hash, ct);

        if (stored is null || stored.IsRevoked) return;

        stored.Revoke(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
    }

    private AuthResponse IssueTokens(User user, DateTimeOffset now)
    {
        var access = tokenService.CreateAccessToken(user);
        var rawRefresh = tokenService.GenerateRefreshToken();
        var refresh = RefreshToken.Issue(user.Id, tokenService.HashRefreshToken(rawRefresh), now, tokenService.RefreshTokenLifetime);
        refreshTokens.Add(refresh);

        return new AuthResponse(
            access.Token,
            access.ExpiresAtUtc,
            rawRefresh,
            refresh.ExpiresAtUtc,
            new UserDto(user.Id, user.FullName, user.Email));
    }

    private async Task RevokeAllActiveTokensAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var active = await refreshTokens.GetActiveForUserAsync(userId, now, ct);
        foreach (var token in active)
            token.Revoke(now);
    }
}

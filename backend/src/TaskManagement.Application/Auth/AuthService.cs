using FluentValidation;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

internal sealed class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("An account with this email already exists.");

        var user = User.Create(request.FullName, email, clock.GetUtcNow());
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password));
        users.Add(user);

        await unitOfWork.SaveChangesAsync(ct);
        return IssueToken(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        var user = await users.GetByEmailAsync(email, ct);
        if (user is null || !passwordHasher.Verify(user, request.Password))
            throw new AuthenticationFailedException(InvalidCredentials);

        return IssueToken(user);
    }

    private AuthResponse IssueToken(User user)
    {
        var access = tokenService.CreateAccessToken(user);
        return new AuthResponse(access.Token, access.ExpiresAtUtc, new UserDto(user.Id, user.FullName, user.Email));
    }
}

using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);

    string GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);

    TimeSpan RefreshTokenLifetime { get; }
}

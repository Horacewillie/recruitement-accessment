using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);

    /// <summary>Returns a cryptographically random, URL-safe token.</summary>
    string GenerateRefreshToken();

    /// <summary>Deterministic hash used to store and look up refresh tokens.</summary>
    string HashRefreshToken(string refreshToken);

    TimeSpan RefreshTokenLifetime { get; }
}

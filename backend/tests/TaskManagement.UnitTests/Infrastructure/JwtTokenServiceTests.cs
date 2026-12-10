using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TaskManagement.Domain.Entities;
using TaskManagement.Infrastructure.Auth;

namespace TaskManagement.UnitTests.Infrastructure;

public class JwtTokenServiceTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));

    private JwtTokenService CreateSut() => new(Options.Create(new JwtOptions
    {
        Issuer = "issuer",
        Audience = "audience",
        SigningKey = "unit-test-signing-key-that-is-long-enough-123",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7
    }), _clock);

    [Fact]
    public void Access_token_contains_subject_and_short_expiry()
    {
        var user = User.Create("Jane", "jane@example.com", _clock.GetUtcNow());

        var token = CreateSut().CreateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.Token);

        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal(_clock.GetUtcNow().AddMinutes(15), token.ExpiresAtUtc);
    }

    [Fact]
    public void Refresh_token_hash_is_deterministic_and_not_the_raw_value()
    {
        var sut = CreateSut();
        var raw = sut.GenerateRefreshToken();

        Assert.Equal(sut.HashRefreshToken(raw), sut.HashRefreshToken(raw));
        Assert.NotEqual(raw, sut.HashRefreshToken(raw));
    }
}

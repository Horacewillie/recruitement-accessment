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
        Assert.Equal("issuer", jwt.Issuer);
        Assert.Contains("audience", jwt.Audiences);
        Assert.Equal(_clock.GetUtcNow().AddMinutes(15), token.ExpiresAtUtc);
        Assert.Equal(token.ExpiresAtUtc.UtcDateTime, jwt.ValidTo, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Refresh_tokens_are_random_and_long()
    {
        var sut = CreateSut();
        var tokens = Enumerable.Range(0, 100).Select(_ => sut.GenerateRefreshToken()).ToList();

        Assert.Equal(100, tokens.Distinct().Count());
        Assert.All(tokens, t => Assert.True(t.Length >= 80));
    }

    [Fact]
    public void Refresh_token_hash_is_deterministic_and_not_the_raw_value()
    {
        var sut = CreateSut();
        var raw = sut.GenerateRefreshToken();

        Assert.Equal(sut.HashRefreshToken(raw), sut.HashRefreshToken(raw));
        Assert.NotEqual(raw, sut.HashRefreshToken(raw));
        Assert.NotEqual(sut.HashRefreshToken(raw), sut.HashRefreshToken(raw + "x"));
    }

    [Fact]
    public void Password_hasher_verifies_only_the_correct_password()
    {
        var hasher = new PasswordHasherService();
        var user = User.Create("Jane", "jane@example.com", _clock.GetUtcNow());
        user.SetPasswordHash(hasher.Hash(user, "Password1"));

        Assert.NotEqual("Password1", user.PasswordHash);
        Assert.True(hasher.Verify(user, "Password1"));
        Assert.False(hasher.Verify(user, "password1"));
    }
}

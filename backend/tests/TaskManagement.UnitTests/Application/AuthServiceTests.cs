using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Common;
using TaskManagement.Infrastructure.Auth;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.UnitTests.Application;

public class AuthServiceTests : IDisposable
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var tokens = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "i",
            Audience = "a",
            SigningKey = "unit-test-signing-key-that-is-long-enough-123",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        }), _clock);

        _sut = new AuthService(
            _db, new PasswordHasherService(), tokens, _clock,
            new RegisterRequestValidator(), new LoginRequestValidator(),
            new RefreshRequestValidator(), new LogoutRequestValidator());
    }

    public void Dispose() => _db.Dispose();

    private Task<AuthResponse> Register(string email = "Jane@Example.com") =>
        _sut.RegisterAsync(new RegisterRequest("Jane Doe", email, "Password1"));

    [Fact]
    public async Task Register_normalizes_email_and_stores_hashed_refresh_token()
    {
        var response = await Register();

        Assert.Equal("jane@example.com", response.User.Email);
        var stored = Assert.Single(_db.RefreshTokens);
        Assert.NotEqual(response.RefreshToken, stored.TokenHash);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email_case_insensitively()
    {
        await Register("jane@example.com");
        await Assert.ThrowsAsync<ConflictException>(() => Register(" JANE@example.com "));
    }

    [Fact]
    public async Task Login_fails_with_wrong_password_or_unknown_user()
    {
        await Register();

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.LoginAsync(new LoginRequest("jane@example.com", "WrongPass1")));
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.LoginAsync(new LoginRequest("nobody@example.com", "Password1")));
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_old_token_cannot_be_reused()
    {
        var first = await Register();

        var second = await _sut.RefreshAsync(new RefreshRequest(first.RefreshToken));
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.RefreshAsync(new RefreshRequest(first.RefreshToken)));
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_all_sessions()
    {
        var first = await Register();
        var second = await _sut.RefreshAsync(new RefreshRequest(first.RefreshToken));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.RefreshAsync(new RefreshRequest(first.RefreshToken)));

        // The legitimate (latest) token is now revoked as well.
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.RefreshAsync(new RefreshRequest(second.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_fails_after_expiry()
    {
        var response = await Register();
        _clock.Advance(TimeSpan.FromDays(8));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.RefreshAsync(new RefreshRequest(response.RefreshToken)));
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token_and_is_idempotent()
    {
        var response = await Register();

        await _sut.LogoutAsync(new LogoutRequest(response.RefreshToken));
        await _sut.LogoutAsync(new LogoutRequest(response.RefreshToken));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _sut.RefreshAsync(new RefreshRequest(response.RefreshToken)));
    }
}

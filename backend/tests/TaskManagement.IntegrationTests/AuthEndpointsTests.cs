using System.Net;
using System.Net.Http.Json;
using TaskManagement.Application.Auth;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Register_then_login_returns_tokens()
    {
        var client = factory.CreateClient();
        var email = $"login-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Jane", email, "Password123"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email.ToUpperInvariant(), "Password123"));
        var auth = await login.ReadAsync<AuthResponse>();

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.False(string.IsNullOrEmpty(auth.RefreshToken));
        Assert.Equal(email, auth.User.Email);
    }

    [Fact]
    public async Task Duplicate_registration_returns_409_problem()
    {
        var (_, auth) = await factory.CreateUserClientAsync();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Again", auth.User.Email, "Password123"));

        await response.AssertProblemAsync(409);
    }

    [Fact]
    public async Task Invalid_registration_returns_400_with_field_errors()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("", "bad", "short"));

        var problem = await response.AssertProblemAsync(400);
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("FullName", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Password", out _));
    }

    [Fact]
    public async Task Wrong_password_returns_401_problem()
    {
        var (_, auth) = await factory.CreateUserClientAsync();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(auth.User.Email, "WrongPassword1"));

        await response.AssertProblemAsync(401);
    }

    [Fact]
    public async Task Refresh_rotates_and_rejects_reuse()
    {
        var (_, auth) = await factory.CreateUserClientAsync();
        var client = factory.CreateClient();

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var rotated = await refreshed.ReadAsync<AuthResponse>();
        Assert.NotEqual(auth.RefreshToken, rotated.RefreshToken);

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        await reuse.AssertProblemAsync(401);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        var (_, auth) = await factory.CreateUserClientAsync();
        var client = factory.CreateClient();

        var logout = await client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        await refresh.AssertProblemAsync(401);
    }

    [Fact]
    public async Task Task_endpoints_require_a_valid_token()
    {
        var client = factory.CreateClient();

        var anonymous = await client.GetAsync("/api/tasks");
        await anonymous.AssertProblemAsync(401);

        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-jwt");
        var garbage = await client.GetAsync("/api/tasks/summary");
        await garbage.AssertProblemAsync(401);
    }
}

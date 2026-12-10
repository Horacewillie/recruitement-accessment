using System.Net;
using System.Net.Http.Json;
using TaskManagement.Application.Auth;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Refresh_rotates_and_rejects_reuse()
    {
        var (_, auth) = await factory.CreateUserClientAsync();
        var client = factory.CreateClient();

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        await reuse.AssertProblemAsync(401);
    }

    [Fact]
    public async Task Task_endpoints_require_a_valid_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/tasks");
        await response.AssertProblemAsync(401);
    }
}

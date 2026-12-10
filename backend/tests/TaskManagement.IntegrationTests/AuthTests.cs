namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Task_endpoints_require_a_valid_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/tasks");
        await response.AssertProblemAsync(401);
    }
}

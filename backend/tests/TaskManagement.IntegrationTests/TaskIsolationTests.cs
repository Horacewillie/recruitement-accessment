using System.Net.Http.Json;
using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TaskIsolationTests(ApiFactory factory)
{
    [Fact]
    public async Task User_B_cannot_read_update_or_delete_user_A_tasks()
    {
        var (alice, _) = await factory.CreateUserClientAsync("alice");
        var (bob, _) = await factory.CreateUserClientAsync("bob");
        var task = await alice.CreateTaskAsync("Alice's private task");

        await (await bob.GetAsync($"/api/tasks/{task.Id}")).AssertProblemAsync(404);
        await (await bob.PutAsJsonAsync($"/api/tasks/{task.Id}", task.ToUpdate("hijacked"), ApiFactory.Json)).AssertProblemAsync(404);
        await (await bob.DeleteAsync($"/api/tasks/{task.Id}")).AssertProblemAsync(404);

        // Same response as for an id that does not exist at all: existence is not leaked.
        await (await bob.GetAsync($"/api/tasks/{Guid.NewGuid()}")).AssertProblemAsync(404);

        var stillThere = await (await alice.GetAsync($"/api/tasks/{task.Id}")).ReadAsync<TaskDto>();
        Assert.Equal("Alice's private task", stillThere.Title);
    }

    [Fact]
    public async Task Lists_and_summary_only_include_own_tasks()
    {
        var (alice, _) = await factory.CreateUserClientAsync("alice");
        var (bob, _) = await factory.CreateUserClientAsync("bob");
        await alice.CreateTaskAsync("A1");
        await alice.CreateTaskAsync("A2");
        await bob.CreateTaskAsync("B1");

        var bobList = await (await bob.GetAsync("/api/tasks")).ReadAsync<PagedResult<TaskDto>>();
        var bobSummary = await (await bob.GetAsync("/api/tasks/summary")).ReadAsync<TaskSummaryDto>();

        Assert.Equal(1, bobList.TotalCount);
        Assert.Equal("B1", Assert.Single(bobList.Items).Title);
        Assert.Equal(1, bobSummary.Total);
    }
}

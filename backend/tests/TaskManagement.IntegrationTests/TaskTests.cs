using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TaskTests(ApiFactory factory)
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
    }

    [Fact]
    public async Task Filters_searches_and_paginates_in_sql()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        for (var i = 1; i <= 5; i++)
            await client.CreateTaskAsync($"Meeting {i}", TaskPriority.High, dueInDays: i);
        await client.CreateTaskAsync("Deploy release", TaskPriority.Low);

        var result = await (await client.GetAsync("/api/tasks?search=meeting&priority=High&sortBy=dueDate&page=2&pageSize=2"))
            .ReadAsync<PagedResult<TaskDto>>();

        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(["Meeting 3", "Meeting 4"], result.Items.Select(t => t.Title));
    }

    [Fact]
    public async Task Stale_row_version_returns_409_problem()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        var task = await client.CreateTaskAsync("Shared");

        var first = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", task.ToUpdate("First edit"), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", task.ToUpdate("Second edit"), ApiFactory.Json);
        await second.AssertProblemAsync(409);
    }

    [Fact]
    public async Task Due_date_in_the_past_returns_400_problem()
    {
        var (client, _) = await factory.CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Late", null, DateTimeOffset.UtcNow.AddHours(-1), TaskPriority.Low), ApiFactory.Json);

        var problem = await response.AssertProblemAsync(400);
        Assert.True(problem.GetProperty("errors").TryGetProperty("DueDateUtc", out _));
    }

    [Fact]
    public async Task Summary_counts_statuses_and_overdue()
    {
        var (client, auth) = await factory.CreateUserClientAsync();
        var a = await client.CreateTaskAsync("a");
        await client.CreateTaskAsync("b");
        await client.PutAsJsonAsync($"/api/tasks/{a.Id}", a.ToUpdate(status: TaskItemStatus.Completed), ApiFactory.Json);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTimeOffset.UtcNow;
            db.Tasks.Add(TaskItem.Create(auth.User.Id, "overdue", null, now.AddDays(-1), TaskPriority.High, now.AddDays(-2)));
            await db.SaveChangesAsync();
        }

        var summary = await (await client.GetAsync("/api/tasks/summary")).ReadAsync<TaskSummaryDto>();

        Assert.Equal(new TaskSummaryDto(Total: 3, Pending: 2, InProgress: 0, Completed: 1, Overdue: 1), summary);
    }
}

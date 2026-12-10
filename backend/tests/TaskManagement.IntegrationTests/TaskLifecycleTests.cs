using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TaskLifecycleTests(ApiFactory factory)
{
    [Fact]
    public async Task Create_get_update_delete_roundtrip()
    {
        var (client, _) = await factory.CreateUserClientAsync();

        var created = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Write docs", "README", DateTimeOffset.UtcNow.AddDays(2), TaskPriority.High), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var task = await created.ReadAsync<TaskDto>();
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.NotEmpty(task.RowVersion);

        var updated = await client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            task.ToUpdate("Write better docs", TaskItemStatus.Completed), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await updated.ReadAsync<TaskDto>();
        Assert.Equal("Write better docs", after.Title);
        Assert.NotEqual(task.RowVersion, after.RowVersion);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);
        await (await client.GetAsync($"/api/tasks/{task.Id}")).AssertProblemAsync(404);
    }

    [Fact]
    public async Task Stale_row_version_returns_409_problem()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        var task = await client.CreateTaskAsync("Shared");

        var first = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", task.ToUpdate("First edit"), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Second edit still carries the original RowVersion.
        var second = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", task.ToUpdate("Second edit"), ApiFactory.Json);
        await second.AssertProblemAsync(409);

        var current = await (await client.GetAsync($"/api/tasks/{task.Id}")).ReadAsync<TaskDto>();
        Assert.Equal("First edit", current.Title);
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
    public async Task Invalid_status_transition_returns_400_problem()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        var task = await client.CreateTaskAsync();
        var completed = await (await client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            task.ToUpdate(status: TaskItemStatus.Completed), ApiFactory.Json)).ReadAsync<TaskDto>();

        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            completed.ToUpdate(status: TaskItemStatus.Pending), ApiFactory.Json);

        await response.AssertProblemAsync(400);
    }

    [Fact]
    public async Task Summary_counts_statuses_and_overdue()
    {
        var (client, auth) = await factory.CreateUserClientAsync();
        var a = await client.CreateTaskAsync("a");
        var b = await client.CreateTaskAsync("b");
        await client.CreateTaskAsync("c");
        await client.PutAsJsonAsync($"/api/tasks/{a.Id}", a.ToUpdate(status: TaskItemStatus.InProgress), ApiFactory.Json);
        await client.PutAsJsonAsync($"/api/tasks/{b.Id}", b.ToUpdate(status: TaskItemStatus.Completed), ApiFactory.Json);

        // Overdue tasks cannot be created through the API, so insert them directly.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTimeOffset.UtcNow;
            db.Tasks.Add(TaskItem.Create(auth.User.Id, "overdue", null, now.AddDays(-1), TaskPriority.High, now.AddDays(-2)));
            var overdueButDone = TaskItem.Create(auth.User.Id, "done late", null, now.AddDays(-1), TaskPriority.Low, now.AddDays(-2));
            overdueButDone.ChangeStatus(TaskItemStatus.Completed);
            db.Tasks.Add(overdueButDone);
            await db.SaveChangesAsync();
        }

        var summary = await (await client.GetAsync("/api/tasks/summary")).ReadAsync<TaskSummaryDto>();

        Assert.Equal(new TaskSummaryDto(Total: 5, Pending: 2, InProgress: 1, Completed: 2, Overdue: 1), summary);
    }
}

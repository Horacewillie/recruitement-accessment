using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TaskQueryTests(ApiFactory factory)
{
    [Fact]
    public async Task Search_is_case_insensitive_on_title()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        await client.CreateTaskAsync("Weekly MEETING notes");
        await client.CreateTaskAsync("Deploy release");

        var result = await (await client.GetAsync("/api/tasks?search=meeting")).ReadAsync<PagedResult<TaskDto>>();

        Assert.Equal("Weekly MEETING notes", Assert.Single(result.Items).Title);
    }

    [Fact]
    public async Task Filters_by_status_and_priority()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        var high = await client.CreateTaskAsync("high", TaskPriority.High);
        await client.CreateTaskAsync("low", TaskPriority.Low);
        await client.CreateTaskAsync("high but pending", TaskPriority.High);
        await client.PutAsJsonAsync($"/api/tasks/{high.Id}", high.ToUpdate(status: TaskItemStatus.InProgress), ApiFactory.Json);

        var result = await (await client.GetAsync("/api/tasks?status=InProgress&priority=High"))
            .ReadAsync<PagedResult<TaskDto>>();

        Assert.Equal(high.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public async Task Sorts_by_priority_descending()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        await client.CreateTaskAsync("m", TaskPriority.Medium);
        await client.CreateTaskAsync("l", TaskPriority.Low);
        await client.CreateTaskAsync("h", TaskPriority.High);

        var result = await (await client.GetAsync("/api/tasks?sortBy=priority&sortOrder=desc"))
            .ReadAsync<PagedResult<TaskDto>>();

        Assert.Equal(["h", "m", "l"], result.Items.Select(t => t.Title));
    }

    [Fact]
    public async Task Paginates_with_metadata()
    {
        var (client, _) = await factory.CreateUserClientAsync();
        for (var i = 1; i <= 5; i++)
            await client.CreateTaskAsync($"task {i}", dueInDays: i);

        var page2 = await client.GetAsync("/api/tasks?sortBy=dueDate&sortOrder=asc&page=2&pageSize=2");
        var json = await page2.Content.ReadFromJsonAsync<JsonElement>();
        var result = json.Deserialize<PagedResult<TaskDto>>(ApiFactory.Json)!;

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, json.GetProperty("totalPages").GetInt32());
        Assert.Equal(["task 3", "task 4"], result.Items.Select(t => t.Title));
    }

    [Theory]
    [InlineData("/api/tasks?page=0")]
    [InlineData("/api/tasks?pageSize=1000")]
    [InlineData("/api/tasks?sortBy=title")]
    [InlineData("/api/tasks?status=Unknown")]
    public async Task Invalid_query_returns_400_problem(string url)
    {
        var (client, _) = await factory.CreateUserClientAsync();
        await (await client.GetAsync(url)).AssertProblemAsync(400);
    }
}

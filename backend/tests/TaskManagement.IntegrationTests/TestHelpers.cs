using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests;

internal static class TestHelpers
{
    public static async Task<TaskDto> CreateTaskAsync(
        this HttpClient client,
        string title = "Task",
        TaskPriority priority = TaskPriority.Medium,
        int dueInDays = 1)
    {
        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest(title, null, DateTimeOffset.UtcNow.AddDays(dueInDays), priority), ApiFactory.Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(ApiFactory.Json))!;
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(ApiFactory.Json))!;

    /// <summary>Asserts the body is an RFC 9457 problem document carrying a traceId.</summary>
    public static async Task<JsonElement> AssertProblemAsync(this HttpResponseMessage response, int expectedStatus)
    {
        Assert.Equal(expectedStatus, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedStatus, body.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        Assert.False(body.TryGetProperty("exception", out _));
        return body;
    }

    public static UpdateTaskRequest ToUpdate(this TaskDto task, string? title = null, TaskItemStatus? status = null) =>
        new(title ?? task.Title, task.Description, task.DueDateUtc, task.Priority, status ?? task.Status, task.RowVersion);
}

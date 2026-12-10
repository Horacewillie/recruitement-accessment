using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application;

public class ValidatorTests
{
    [Theory]
    [InlineData("Jane Doe", "jane@example.com", "Password1", true)]
    [InlineData("", "jane@example.com", "Password1", false)]
    [InlineData("Jane", "not-an-email", "Password1", false)]
    [InlineData("Jane", "jane@example.com", "short1", false)]
    [InlineData("Jane", "jane@example.com", "NoDigitsHere", false)]
    [InlineData("Jane", "jane@example.com", "12345678", false)]
    public void Register_validation(string name, string email, string password, bool valid)
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequest(name, email, password));
        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void Create_task_requires_title_due_date_and_priority()
    {
        var result = new CreateTaskRequestValidator().Validate(new CreateTaskRequest(" ", null, null, null));

        var fields = result.Errors.Select(e => e.PropertyName).ToHashSet();
        Assert.Contains(nameof(CreateTaskRequest.Title), fields);
        Assert.Contains(nameof(CreateTaskRequest.DueDateUtc), fields);
        Assert.Contains(nameof(CreateTaskRequest.Priority), fields);
    }

    [Fact]
    public void Update_task_requires_row_version()
    {
        var request = new UpdateTaskRequest("t", null, DateTimeOffset.UtcNow, TaskPriority.Low, TaskItemStatus.Pending, []);

        var result = new UpdateTaskRequestValidator().Validate(request);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskRequest.RowVersion));
    }

    [Theory]
    [InlineData(1, 10, "dueDate", "asc", true)]
    [InlineData(1, 10, "PRIORITY", "DESC", true)]
    [InlineData(0, 10, null, null, false)]
    [InlineData(1, 0, null, null, false)]
    [InlineData(1, 101, null, null, false)]
    [InlineData(1, 10, "title", null, false)]
    [InlineData(1, 10, null, "sideways", false)]
    public void Task_query_validation(int page, int pageSize, string? sortBy, string? sortOrder, bool valid)
    {
        var query = new TaskQuery { Page = page, PageSize = pageSize, SortBy = sortBy, SortOrder = sortOrder };
        Assert.Equal(valid, new TaskQueryValidator().Validate(query).IsValid);
    }
}

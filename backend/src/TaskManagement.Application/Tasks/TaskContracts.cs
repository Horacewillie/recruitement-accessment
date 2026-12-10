using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset DueDateUtc,
    TaskPriority Priority,
    TaskItemStatus Status,
    bool IsOverdue,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    byte[] RowVersion);

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    DateTimeOffset? DueDateUtc,
    TaskPriority? Priority);

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    DateTimeOffset? DueDateUtc,
    TaskPriority? Priority,
    TaskItemStatus? Status,
    byte[]? RowVersion);

public sealed record TaskSummaryDto(int Total, int Pending, int InProgress, int Completed, int Overdue);

public static class TaskSortFields
{
    public const string DueDate = "dueDate";
    public const string Priority = "priority";
    public const string CreatedAt = "createdAt";

    public static readonly string[] All = [DueDate, Priority, CreatedAt];
}

public sealed class TaskQuery
{
    public const int MaxPageSize = 100;

    public string? Search { get; init; }
    public TaskItemStatus? Status { get; init; }
    public TaskPriority? Priority { get; init; }
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

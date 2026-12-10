using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// Task aggregate. All invariants (title/description length, due date rules and
/// status transitions) live here so controllers and services cannot bypass them.
/// </summary>
public class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    private TaskItem() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTimeOffset DueDateUtc { get; private set; }
    public TaskPriority Priority { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public User? User { get; private set; }

    public static TaskItem Create(
        Guid userId,
        string title,
        string? description,
        DateTimeOffset dueDateUtc,
        TaskPriority priority,
        DateTimeOffset nowUtc)
    {
        if (userId == Guid.Empty)
            throw new DomainValidationException(nameof(UserId), "A task must belong to a user.");

        EnsureDueDateNotInPast(dueDateUtc, nowUtc);

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = TaskItemStatus.Pending,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
        task.SetDetails(title, description, dueDateUtc, priority);
        return task;
    }

    public void Update(
        string title,
        string? description,
        DateTimeOffset dueDateUtc,
        TaskPriority priority,
        TaskItemStatus status,
        DateTimeOffset nowUtc)
    {
        // Existing tasks may legitimately be overdue; only reject *moving* the due date into the past.
        if (dueDateUtc.ToUniversalTime() != DueDateUtc)
            EnsureDueDateNotInPast(dueDateUtc, nowUtc);

        SetDetails(title, description, dueDateUtc, priority);
        ChangeStatus(status);
        UpdatedAtUtc = nowUtc;
    }

    public void ChangeStatus(TaskItemStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            throw new DomainValidationException(nameof(Status), "Status is invalid.");

        if (newStatus == Status) return;

        if (!CanTransition(Status, newStatus))
            throw new DomainValidationException(
                nameof(Status),
                $"Cannot change status from {Status} to {newStatus}.");

        Status = newStatus;
    }

    /// <summary>
    /// Allowed transitions:
    /// Pending -> InProgress | Completed, InProgress -> Pending | Completed,
    /// Completed -> InProgress (re-open). A completed task cannot jump straight back to Pending.
    /// </summary>
    public static bool CanTransition(TaskItemStatus from, TaskItemStatus to) => (from, to) switch
    {
        _ when from == to => true,
        (TaskItemStatus.Pending, _) => true,
        (TaskItemStatus.InProgress, _) => true,
        (TaskItemStatus.Completed, TaskItemStatus.InProgress) => true,
        _ => false
    };

    public bool IsOverdue(DateTimeOffset nowUtc) => IsOverdue(Status, DueDateUtc, nowUtc);

    public static bool IsOverdue(TaskItemStatus status, DateTimeOffset dueDateUtc, DateTimeOffset nowUtc)
        => status != TaskItemStatus.Completed && dueDateUtc < nowUtc;

    private void SetDetails(string title, string? description, DateTimeOffset dueDateUtc, TaskPriority priority)
    {
        var errors = new Dictionary<string, string[]>();

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
            errors[nameof(Title)] = ["Title is required."];
        else if (trimmedTitle.Length > TitleMaxLength)
            errors[nameof(Title)] = [$"Title must be at most {TitleMaxLength} characters."];

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > DescriptionMaxLength })
            errors[nameof(Description)] = [$"Description must be at most {DescriptionMaxLength} characters."];

        if (!Enum.IsDefined(priority))
            errors[nameof(Priority)] = ["Priority is invalid."];

        if (errors.Count > 0)
            throw new DomainValidationException(errors);

        Title = trimmedTitle;
        Description = trimmedDescription;
        DueDateUtc = dueDateUtc.ToUniversalTime();
        Priority = priority;
    }

    private static void EnsureDueDateNotInPast(DateTimeOffset dueDateUtc, DateTimeOffset nowUtc)
    {
        if (dueDateUtc.ToUniversalTime() < nowUtc)
            throw new DomainValidationException(nameof(DueDateUtc), "Due date cannot be in the past.");
    }
}

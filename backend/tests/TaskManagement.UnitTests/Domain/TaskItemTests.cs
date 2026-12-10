using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    private static TaskItem NewTask(TaskPriority priority = TaskPriority.Medium) =>
        TaskItem.Create(UserId, "  Write report  ", "  details ", Now.AddDays(1), priority, Now);

    [Fact]
    public void Create_sets_defaults_and_trims_input()
    {
        var task = NewTask();

        Assert.Equal("Write report", task.Title);
        Assert.Equal("details", task.Description);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Equal(Now, task.CreatedAtUtc);
        Assert.Equal(Now, task.UpdatedAtUtc);
        Assert.Equal(UserId, task.UserId);
    }

    [Fact]
    public void Create_normalizes_due_date_to_utc()
    {
        var localDue = new DateTimeOffset(2026, 1, 16, 9, 0, 0, TimeSpan.FromHours(3));

        var task = TaskItem.Create(UserId, "t", null, localDue, TaskPriority.Low, Now);

        Assert.Equal(TimeSpan.Zero, task.DueDateUtc.Offset);
        Assert.Equal(localDue.UtcDateTime, task.DueDateUtc.UtcDateTime);
    }

    [Fact]
    public void Create_rejects_due_date_in_the_past()
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(UserId, "t", null, Now.AddMinutes(-1), TaskPriority.Low, Now));

        Assert.Contains(nameof(TaskItem.DueDateUtc), ex.Errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_requires_title(string title)
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(UserId, title, null, Now.AddDays(1), TaskPriority.Low, Now));

        Assert.Contains(nameof(TaskItem.Title), ex.Errors.Keys);
    }

    [Fact]
    public void Create_rejects_too_long_title_and_description()
    {
        var ex = Assert.Throws<DomainValidationException>(() => TaskItem.Create(
            UserId,
            new string('a', TaskItem.TitleMaxLength + 1),
            new string('b', TaskItem.DescriptionMaxLength + 1),
            Now.AddDays(1),
            TaskPriority.Low,
            Now));

        Assert.Contains(nameof(TaskItem.Title), ex.Errors.Keys);
        Assert.Contains(nameof(TaskItem.Description), ex.Errors.Keys);
    }

    [Fact]
    public void Create_requires_user()
    {
        Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(Guid.Empty, "t", null, Now.AddDays(1), TaskPriority.Low, Now));
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending, TaskItemStatus.InProgress, true)]
    [InlineData(TaskItemStatus.Pending, TaskItemStatus.Completed, true)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Pending, true)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Completed, true)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.InProgress, true)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.Pending, false)]
    public void Status_transitions_follow_the_rules(TaskItemStatus from, TaskItemStatus to, bool allowed)
    {
        Assert.Equal(allowed, TaskItem.CanTransition(from, to));
    }

    [Fact]
    public void ChangeStatus_throws_for_disallowed_transition()
    {
        var task = NewTask();
        task.ChangeStatus(TaskItemStatus.Completed);

        Assert.Throws<DomainValidationException>(() => task.ChangeStatus(TaskItemStatus.Pending));
        Assert.Equal(TaskItemStatus.Completed, task.Status);
    }

    [Fact]
    public void Update_allows_keeping_an_existing_past_due_date()
    {
        var task = NewTask();
        var later = Now.AddDays(3); // task is now overdue

        task.Update("New title", null, task.DueDateUtc, TaskPriority.High, TaskItemStatus.InProgress, later);

        Assert.Equal("New title", task.Title);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(later, task.UpdatedAtUtc);
    }

    [Fact]
    public void Update_rejects_moving_due_date_into_the_past()
    {
        var task = NewTask();

        Assert.Throws<DomainValidationException>(() =>
            task.Update("t", null, Now.AddDays(-1), TaskPriority.Low, TaskItemStatus.Pending, Now));
    }

    [Fact]
    public void IsOverdue_is_true_only_when_not_completed_and_due_date_passed()
    {
        var task = NewTask();

        Assert.False(task.IsOverdue(Now));
        Assert.True(task.IsOverdue(Now.AddDays(2)));

        task.ChangeStatus(TaskItemStatus.Completed);
        Assert.False(task.IsOverdue(Now.AddDays(2)));
    }

    [Fact]
    public void IsOverdue_is_false_exactly_at_due_time()
    {
        Assert.False(TaskItem.IsOverdue(TaskItemStatus.Pending, Now, Now));
        Assert.True(TaskItem.IsOverdue(TaskItemStatus.InProgress, Now, Now.AddTicks(1)));
    }
}

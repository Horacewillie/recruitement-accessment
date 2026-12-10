using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    private static TaskItem NewTask() =>
        TaskItem.Create(UserId, "Write report", null, Now.AddDays(1), TaskPriority.Medium, Now);

    [Fact]
    public void Create_rejects_due_date_in_the_past()
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            TaskItem.Create(UserId, "t", null, Now.AddMinutes(-1), TaskPriority.Low, Now));

        Assert.Contains(nameof(TaskItem.DueDateUtc), ex.Errors.Keys);
    }

    [Fact]
    public void Completed_task_cannot_go_back_to_pending()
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
        var later = Now.AddDays(3);

        task.Update("New title", null, task.DueDateUtc, TaskPriority.High, TaskItemStatus.InProgress, later);

        Assert.Equal("New title", task.Title);
        Assert.Equal(later, task.UpdatedAtUtc);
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
}

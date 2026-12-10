using FluentValidation;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Tasks;

public sealed class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Title is required.")
            .MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(TaskItem.DescriptionMaxLength);
        RuleFor(x => x.DueDateUtc).NotNull().WithMessage("Due date is required.");
        RuleFor(x => x.Priority).NotNull().WithMessage("Priority is required.").IsInEnum();
    }
}

public sealed class UpdateTaskRequestValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskRequestValidator()
    {
        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Title is required.")
            .MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(TaskItem.DescriptionMaxLength);
        RuleFor(x => x.DueDateUtc).NotNull().WithMessage("Due date is required.");
        RuleFor(x => x.Priority).NotNull().WithMessage("Priority is required.").IsInEnum();
        RuleFor(x => x.Status).NotNull().WithMessage("Status is required.").IsInEnum();
        RuleFor(x => x.RowVersion)
            .Must(v => v is { Length: > 0 }).WithMessage("RowVersion is required for updates.");
    }
}

public sealed class TaskQueryValidator : AbstractValidator<TaskQuery>
{
    public TaskQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, TaskQuery.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.SortBy)
            .Must(s => s is null || TaskSortFields.All.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"SortBy must be one of: {string.Join(", ", TaskSortFields.All)}.");
        RuleFor(x => x.SortOrder)
            .Must(s => s is null || s.Equals("asc", StringComparison.OrdinalIgnoreCase) || s.Equals("desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("SortOrder must be 'asc' or 'desc'.");
    }
}

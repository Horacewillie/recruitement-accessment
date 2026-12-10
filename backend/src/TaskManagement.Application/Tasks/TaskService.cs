using FluentValidation;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Tasks;

public interface ITaskService
{
    Task<PagedResult<TaskDto>> ListAsync(TaskQuery query, CancellationToken ct = default);
    Task<TaskDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskDto> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<TaskSummaryDto> GetSummaryAsync(CancellationToken ct = default);
}

internal sealed class TaskService(
    ITaskRepository tasks,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock,
    IValidator<TaskQuery> queryValidator,
    IValidator<CreateTaskRequest> createValidator,
    IValidator<UpdateTaskRequest> updateValidator) : ITaskService
{
    private const string TaskResource = "Task";

    public async Task<PagedResult<TaskDto>> ListAsync(TaskQuery query, CancellationToken ct = default)
    {
        await queryValidator.ValidateAndThrowAsync(query, ct);
        return await tasks.ListAsync(currentUser.UserId, query, clock.GetUtcNow(), ct);
    }

    public async Task<TaskDto> GetAsync(Guid id, CancellationToken ct = default) =>
        await tasks.GetDtoAsync(currentUser.UserId, id, clock.GetUtcNow(), ct)
        ?? throw new NotFoundException(TaskResource);

    public async Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var now = clock.GetUtcNow();
        var task = TaskItem.Create(
            currentUser.UserId,
            request.Title,
            request.Description,
            request.DueDateUtc!.Value,
            request.Priority!.Value,
            now);

        tasks.Add(task);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(task, now);
    }

    public async Task<TaskDto> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var task = await tasks.GetForUpdateAsync(currentUser.UserId, id, request.RowVersion!, ct)
                   ?? throw new NotFoundException(TaskResource);

        var now = clock.GetUtcNow();
        task.Update(
            request.Title,
            request.Description,
            request.DueDateUtc!.Value,
            request.Priority!.Value,
            request.Status!.Value,
            now);

        await unitOfWork.SaveChangesAsync(ct);
        return Map(task, now);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        if (!await tasks.DeleteAsync(currentUser.UserId, id, ct))
            throw new NotFoundException(TaskResource);
    }

    public Task<TaskSummaryDto> GetSummaryAsync(CancellationToken ct = default) =>
        tasks.GetSummaryAsync(currentUser.UserId, clock.GetUtcNow(), ct);

    private static TaskDto Map(TaskItem t, DateTimeOffset now) => new(
        t.Id, t.Title, t.Description, t.DueDateUtc, t.Priority, t.Status,
        t.IsOverdue(now), t.CreatedAtUtc, t.UpdatedAtUtc, t.RowVersion);
}

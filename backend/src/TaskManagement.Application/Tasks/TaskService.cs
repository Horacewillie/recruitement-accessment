using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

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
    IAppDbContext db,
    ICurrentUser currentUser,
    TimeProvider clock,
    IValidator<TaskQuery> queryValidator,
    IValidator<CreateTaskRequest> createValidator,
    IValidator<UpdateTaskRequest> updateValidator) : ITaskService
{
    private const string TaskResource = "Task";

    private IQueryable<TaskItem> OwnedTasks => db.Tasks.Where(t => t.UserId == currentUser.UserId);

    public async Task<PagedResult<TaskDto>> ListAsync(TaskQuery query, CancellationToken ct = default)
    {
        await queryValidator.ValidateAndThrowAsync(query, ct);

        var filtered = OwnedTasks.AsNoTracking().ApplyFilters(query);

        var totalCount = await filtered.CountAsync(ct);
        var items = await filtered
            .ApplySorting(query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(TaskQueryExtensions.ToDto(clock.GetUtcNow()))
            .ToListAsync(ct);

        return new PagedResult<TaskDto>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<TaskDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        return await OwnedTasks.AsNoTracking()
                   .Where(t => t.Id == id)
                   .Select(TaskQueryExtensions.ToDto(clock.GetUtcNow()))
                   .SingleOrDefaultAsync(ct)
               ?? throw new NotFoundException(TaskResource);
    }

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

        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return Map(task, now);
    }

    public async Task<TaskDto> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var task = await OwnedTasks.SingleOrDefaultAsync(t => t.Id == id, ct)
                   ?? throw new NotFoundException(TaskResource);

        // Compare against the version the client last saw, not the one we just loaded.
        db.Entry(task).Property(t => t.RowVersion).OriginalValue = request.RowVersion!;

        var now = clock.GetUtcNow();
        task.Update(
            request.Title,
            request.Description,
            request.DueDateUtc!.Value,
            request.Priority!.Value,
            request.Status!.Value,
            now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                "The task was modified by someone else. Reload it and apply your changes again.");
        }

        return Map(task, now);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var deleted = await OwnedTasks.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
            throw new NotFoundException(TaskResource);
    }

    public async Task<TaskSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();

        // Single aggregate query: SELECT COUNT(*), COUNT(CASE ...), ... GROUP BY constant.
        var summary = await OwnedTasks.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new TaskSummaryDto(
                g.Count(),
                g.Count(t => t.Status == TaskItemStatus.Pending),
                g.Count(t => t.Status == TaskItemStatus.InProgress),
                g.Count(t => t.Status == TaskItemStatus.Completed),
                g.Count(t => t.Status != TaskItemStatus.Completed && t.DueDateUtc < now)))
            .SingleOrDefaultAsync(ct);

        return summary ?? new TaskSummaryDto(0, 0, 0, 0, 0);
    }

    private static TaskDto Map(TaskItem t, DateTimeOffset now) => new(
        t.Id, t.Title, t.Description, t.DueDateUtc, t.Priority, t.Status,
        t.IsOverdue(now), t.CreatedAtUtc, t.UpdatedAtUtc, t.RowVersion);
}

using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

public sealed class TaskRepository(AppDbContext db) : ITaskRepository
{
    private IQueryable<TaskItem> Owned(Guid userId) => db.Tasks.Where(t => t.UserId == userId);

    public async Task<PagedResult<TaskDto>> ListAsync(Guid userId, TaskQuery query, DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        var filtered = Owned(userId).AsNoTracking().ApplyFilters(query);

        var totalCount = await filtered.CountAsync(ct);
        var items = await filtered
            .ApplySorting(query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(TaskQueryExtensions.ToDto(nowUtc))
            .ToListAsync(ct);

        return new PagedResult<TaskDto>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<TaskDto?> GetDtoAsync(Guid userId, Guid taskId, DateTimeOffset nowUtc, CancellationToken ct = default) =>
        Owned(userId).AsNoTracking()
            .Where(t => t.Id == taskId)
            .Select(TaskQueryExtensions.ToDto(nowUtc))
            .SingleOrDefaultAsync(ct);

    public async Task<TaskItem?> GetForUpdateAsync(Guid userId, Guid taskId, byte[] expectedRowVersion, CancellationToken ct = default)
    {
        var task = await Owned(userId).SingleOrDefaultAsync(t => t.Id == taskId, ct);
        if (task is not null)
            db.Entry(task).Property(t => t.RowVersion).OriginalValue = expectedRowVersion;
        return task;
    }

    public async Task<TaskSummaryDto> GetSummaryAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        var summary = await Owned(userId).AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new TaskSummaryDto(
                g.Count(),
                g.Count(t => t.Status == TaskItemStatus.Pending),
                g.Count(t => t.Status == TaskItemStatus.InProgress),
                g.Count(t => t.Status == TaskItemStatus.Completed),
                g.Count(t => t.Status != TaskItemStatus.Completed && t.DueDateUtc < nowUtc)))
            .SingleOrDefaultAsync(ct);

        return summary ?? new TaskSummaryDto(0, 0, 0, 0, 0);
    }

    public void Add(TaskItem task) => db.Tasks.Add(task);

    public async Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken ct = default) =>
        await Owned(userId).Where(t => t.Id == taskId).ExecuteDeleteAsync(ct) > 0;
}

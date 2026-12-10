using System.Linq.Expressions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

internal static class TaskQueryExtensions
{
    public static IQueryable<TaskItem> ApplyFilters(this IQueryable<TaskItem> source, TaskQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            source = source.Where(t => t.Title.Contains(term));
        }

        if (query.Status is { } status)
            source = source.Where(t => t.Status == status);

        if (query.Priority is { } priority)
            source = source.Where(t => t.Priority == priority);

        return source;
    }

    public static IQueryable<TaskItem> ApplySorting(this IQueryable<TaskItem> source, TaskQuery query)
    {
        var descending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<TaskItem> ordered = (query.SortBy?.ToLowerInvariant()) switch
        {
            "priority" => descending ? source.OrderByDescending(t => t.Priority) : source.OrderBy(t => t.Priority),
            "createdat" => descending ? source.OrderByDescending(t => t.CreatedAtUtc) : source.OrderBy(t => t.CreatedAtUtc),
            _ => descending ? source.OrderByDescending(t => t.DueDateUtc) : source.OrderBy(t => t.DueDateUtc)
        };

        return ordered.ThenBy(t => t.Id);
    }

    public static Expression<Func<TaskItem, TaskDto>> ToDto(DateTimeOffset nowUtc) => t => new TaskDto(
        t.Id,
        t.Title,
        t.Description,
        t.DueDateUtc,
        t.Priority,
        t.Status,
        t.Status != TaskItemStatus.Completed && t.DueDateUtc < nowUtc,
        t.CreatedAtUtc,
        t.UpdatedAtUtc,
        t.RowVersion);
}

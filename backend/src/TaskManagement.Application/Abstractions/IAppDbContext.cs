using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

/// <summary>
/// Narrow view of the EF Core context used by application services. Using EF Core's
/// IQueryable directly (instead of a repository per entity) keeps filtering, paging
/// and projections composable and translated to SQL.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<TaskItem> Tasks { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

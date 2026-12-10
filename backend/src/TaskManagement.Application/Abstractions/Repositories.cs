using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface IUserRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    void Add(User user);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveForUserAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken ct = default);
    void Add(RefreshToken token);
}

public interface ITaskRepository
{
    Task<PagedResult<TaskDto>> ListAsync(Guid userId, TaskQuery query, DateTimeOffset nowUtc, CancellationToken ct = default);
    Task<TaskDto?> GetDtoAsync(Guid userId, Guid taskId, DateTimeOffset nowUtc, CancellationToken ct = default);
    Task<TaskItem?> GetForUpdateAsync(Guid userId, Guid taskId, byte[] expectedRowVersion, CancellationToken ct = default);
    Task<TaskSummaryDto> GetSummaryAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken ct = default);
    void Add(TaskItem task);
    Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

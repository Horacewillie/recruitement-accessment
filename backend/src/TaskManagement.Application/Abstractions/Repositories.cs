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

public interface ITaskRepository
{
    Task<PagedResult<TaskDto>> ListAsync(Guid userId, TaskQuery query, DateTimeOffset nowUtc, CancellationToken ct = default);
    Task<TaskDto?> GetDtoAsync(Guid userId, Guid taskId, DateTimeOffset nowUtc, CancellationToken ct = default);
    Task<TaskItem?> GetForUpdateAsync(Guid userId, Guid taskId, byte[] expectedRowVersion, CancellationToken ct = default);
    void Add(TaskItem task);
    Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

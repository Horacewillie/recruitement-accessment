using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// Idempotent development seed: creates a demo account with a handful of tasks
/// only when that account does not exist yet.
/// </summary>
public sealed class DbSeeder(AppDbContext db, IPasswordHasher hasher, TimeProvider clock, ILogger<DbSeeder> logger)
{
    public const string DemoEmail = "demo@taskmanager.local";
    public const string DemoPassword = "Password123";

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(u => u.Email == DemoEmail, ct))
        {
            logger.LogInformation("Seed data already present, skipping.");
            return;
        }

        var now = clock.GetUtcNow();
        var user = User.Create("Demo User", DemoEmail, now);
        user.SetPasswordHash(hasher.Hash(user, DemoPassword));
        db.Users.Add(user);

        var samples = new (string Title, int Days, TaskPriority Priority, TaskItemStatus Status)[]
        {
            ("Prepare sprint planning meeting", 1, TaskPriority.High, TaskItemStatus.Pending),
            ("Review pull requests", 2, TaskPriority.Medium, TaskItemStatus.InProgress),
            ("Update onboarding documentation", 5, TaskPriority.Low, TaskItemStatus.Pending),
            ("Quarterly report draft", 7, TaskPriority.High, TaskItemStatus.InProgress),
            ("Team retrospective meeting notes", 3, TaskPriority.Medium, TaskItemStatus.Completed),
            ("Renew SSL certificates", 10, TaskPriority.High, TaskItemStatus.Pending),
            ("Clean up feature flags", 14, TaskPriority.Low, TaskItemStatus.Pending),
        };

        foreach (var (title, days, priority, status) in samples)
        {
            var task = TaskItem.Create(user.Id, title, null, now.AddDays(days), priority, now);
            task.ChangeStatus(status);
            db.Tasks.Add(task);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded demo user {Email}.", DemoEmail);
    }
}

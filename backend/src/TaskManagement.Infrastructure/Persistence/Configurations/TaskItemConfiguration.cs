using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Title).HasMaxLength(TaskItem.TitleMaxLength).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(TaskItem.DescriptionMaxLength);
        builder.Property(t => t.DueDateUtc).IsRequired();
        builder.Property(t => t.Priority).HasConversion<int>().IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.CreatedAtUtc).IsRequired();
        builder.Property(t => t.UpdatedAtUtc).IsRequired();

        builder.Property(t => t.RowVersion).IsRowVersion();

        // Supports: list filtered by status ordered by due date, and the overdue count.
        builder.HasIndex(t => new { t.UserId, t.Status, t.DueDateUtc });
        // Supports: default list ordered by due date without a status filter.
        builder.HasIndex(t => new { t.UserId, t.DueDateUtc });
        // Supports: sorting by creation date.
        builder.HasIndex(t => new { t.UserId, t.CreatedAtUtc });
    }
}

namespace TaskManagement.Domain.Enums;

// Stored as int so that sorting by priority happens naturally in SQL (Low < Medium < High).
public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2
}

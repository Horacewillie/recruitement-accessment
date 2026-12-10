namespace TaskManagement.Application.Abstractions;

/// <summary>The authenticated caller. Resolved exclusively from validated JWT claims.</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
}

namespace TaskManagement.Domain.Exceptions;

/// <summary>
/// Raised when a domain invariant is violated. Carries field-level errors so the API
/// can translate it into a 400 ValidationProblemDetails response.
/// </summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    public DomainValidationException(IDictionary<string, string[]> errors)
        : base("One or more domain rules were violated.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

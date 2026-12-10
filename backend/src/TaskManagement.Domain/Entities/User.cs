namespace TaskManagement.Domain.Entities;

public class User
{
    public const int FullNameMaxLength = 150;
    public const int EmailMaxLength = 256;

    private User() { }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;

    /// <summary>Always stored trimmed and lower-cased (see <see cref="NormalizeEmail"/>).</summary>
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public ICollection<TaskItem> Tasks { get; private set; } = new List<TaskItem>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public static User Create(string fullName, string email, DateTimeOffset nowUtc)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = NormalizeEmail(email),
            CreatedAtUtc = nowUtc
        };
    }

    public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

namespace TaskManagement.Domain.Entities;

public class RefreshToken
{
    private RefreshToken() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User? User { get; private set; }

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTimeOffset nowUtc, TimeSpan lifetime) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAtUtc = nowUtc,
        ExpiresAtUtc = nowUtc.Add(lifetime)
    };

    public bool IsRevoked => RevokedAtUtc is not null;

    public bool IsActive(DateTimeOffset nowUtc) => !IsRevoked && nowUtc < ExpiresAtUtc;

    public void Revoke(DateTimeOffset nowUtc, string? replacedByTokenHash = null)
    {
        if (IsRevoked) return;
        RevokedAtUtc = nowUtc;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}

using Microsoft.AspNetCore.Identity;
using TaskManagement.Domain.Entities;
using IAppPasswordHasher = TaskManagement.Application.Abstractions.IPasswordHasher;

namespace TaskManagement.Infrastructure.Auth;


public sealed class PasswordHasherService : IAppPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}

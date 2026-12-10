using System.IdentityModel.Tokens.Jwt;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Api.Infrastructure;

public sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var sub = accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(sub, out var id)
                ? id
                : throw new UnauthorizedAccessException("The access token does not identify a user.");
        }
    }
}

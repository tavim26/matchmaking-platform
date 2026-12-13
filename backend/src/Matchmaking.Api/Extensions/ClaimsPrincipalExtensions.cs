using System.Security.Claims;

namespace Matchmaking.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    // The player id is stored in the "sub" claim of the JWT
    public static Guid? GetPlayerId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst("sub")?.Value, out var id) ? id : null;
}
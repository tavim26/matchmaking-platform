using Matchmaking.Application.Auth;
using Matchmaking.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController(IIdentityService identityService) : ApiControllerBase
{
    [HttpPost("players/{username}/moderator")]
    public async Task<IActionResult> MakeModerator(string username) =>
        await identityService.PromoteToModeratorAsync(username) switch
        {
            PromoteResult.Promoted => Ok(new { message = $"{username} is now a moderator." }),
            PromoteResult.AlreadyModerator => Ok(new { message = "Player is already a moderator." }),
            _ => Fail(StatusCodes.Status404NotFound, "Player not found.")
        };
    
    
    [HttpPost("players/{username}/unban")]
    public async Task<IActionResult> Unban(string username) =>
        await identityService.UnbanAsync(username) switch
        {
            UnbanResult.Unbanned => Ok(new { message = $"{username} is no longer banned." }),
            UnbanResult.NotBanned => Ok(new { message = "Player is not banned." }),
            _ => Fail(StatusCodes.Status404NotFound, "Player not found.")
        };
}
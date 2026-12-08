using Matchmaking.Application.Auth;
using Matchmaking.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Admin)]
public class AdminController(IIdentityService identityService) : ControllerBase
{
    [HttpPost("players/{username}/moderator")]
    public async Task<IActionResult> MakeModerator(string username) =>
        await identityService.PromoteToModeratorAsync(username) switch
        {
            PromoteResult.Promoted => Ok(new { message = $"{username} is now a moderator." }),
            PromoteResult.AlreadyModerator => Ok(new { message = "Player is already a moderator." }),
            _ => NotFound(new { message = "Player not found." })
        };
}
using Matchmaking.Domain.Constants;
using Matchmaking.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Admin)]
public class AdminController(UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpPost("players/{username}/moderator")]
    public async Task<IActionResult> MakeModerator(string username)
    {
        var user = await userManager.FindByNameAsync(username);
        if (user is null)
            return NotFound(new { message = "Player not found." });

        if (await userManager.IsInRoleAsync(user, Roles.Moderator))
            return Ok(new { message = "Player is already a moderator." });

        var result = await userManager.AddToRoleAsync(user, Roles.Moderator);
        
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        return Ok(new { message = $"{user.UserName} is now a moderator." });
    }
}
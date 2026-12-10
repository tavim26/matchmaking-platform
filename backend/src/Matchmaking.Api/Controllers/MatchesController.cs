using Matchmaking.Application.Matches;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MatchesController(IMatchService matchService) : ControllerBase
{
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var playerId))
            return Unauthorized();

        var match = await matchService.GetCurrentMatchAsync(playerId, cancellationToken);
        return match is null ? NotFound(new { message = "You are not in a match." }) : Ok(match);
    }
}
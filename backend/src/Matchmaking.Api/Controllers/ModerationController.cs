using Matchmaking.Application.Matches;
using Matchmaking.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{Roles.Moderator},{Roles.Admin}")]
public class ModerationController(IMatchResultService resultService) : ControllerBase
{
    [HttpGet("disputes")]
    public async Task<IActionResult> GetDisputes(CancellationToken cancellationToken) =>
        Ok(await resultService.GetDisputesAsync(cancellationToken));

    [HttpPost("disputes/{matchId:guid}/resolve")]
    public async Task<IActionResult> Resolve(
        Guid matchId, ScoreRequest request, CancellationToken cancellationToken)
    {
        var result = await resultService.ResolveDisputeAsync(matchId, request, cancellationToken);
        return result switch
        {
            ResolveResult.Resolved => Ok(new { message = "Dispute resolved. The match is completed." }),
            ResolveResult.NotDisputed => Conflict(new { message = "This match is not in dispute." }),
            _ => NotFound(new { message = "Match not found." })
        };
    }
}
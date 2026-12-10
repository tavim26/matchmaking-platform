using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

public record JoinQueueRequest(GameMode Mode);

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QueueController(IQueueService queueService) : ControllerBase
{
    [HttpPost("join")]
    public async Task<IActionResult> Join(JoinQueueRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetPlayerId(out var playerId))
            return Unauthorized();

        var result = await queueService.JoinAsync(playerId, request.Mode, cancellationToken);

        return result switch
        {
            JoinQueueResult.Joined => Ok(new { message = "Joined the queue." }),
            JoinQueueResult.AlreadyQueued => Conflict(new { message = "You are already in the queue." }),
            JoinQueueResult.InMatch => Conflict(new { message = "You are already in a match." }),
            JoinQueueResult.Penalized => StatusCode(StatusCodes.Status429TooManyRequests, new { message = "You are temporarily penalized." }),
            JoinQueueResult.Suspended => StatusCode(StatusCodes.Status403Forbidden, new { message = "Your account is suspended." }),
            _ => NotFound(new { message = "Player not found." })
        };
    }

    [HttpPost("leave")]
    public async Task<IActionResult> Leave()
    {
        if (!TryGetPlayerId(out var playerId))
            return Unauthorized();

        var left = await queueService.LeaveAsync(playerId);
        return left
            ? Ok(new { message = "Left the queue." })
            : Conflict(new { message = "You are not in the queue." });
    }
    

    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        if (!TryGetPlayerId(out var playerId))
            return Unauthorized();

        var status = await queueService.GetStatusAsync(playerId);
        return status is null
            ? NotFound(new { message = "You are not in the queue." })
            : Ok(status);
    }

    
    // The player id is stored in the "sub" claim of the JWT
    private bool TryGetPlayerId(out Guid playerId) => Guid.TryParse(User.FindFirst("sub")?.Value, out playerId);
}
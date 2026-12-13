using Matchmaking.Api.Extensions;
using Matchmaking.Application.Queue;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[Authorize]
public class QueueController(IQueueService queueService) : ApiControllerBase
{
    [HttpPost("join")]
    public async Task<IActionResult> Join(JoinQueueRequest request, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        var result = await queueService.JoinAsync(playerId, request.Mode, cancellationToken);

        return result switch
        {
            JoinQueueResult.Joined => Ok(new { message = "Joined the queue." }),
            JoinQueueResult.AlreadyQueued => Fail(StatusCodes.Status409Conflict, "You are already in the queue."),
            JoinQueueResult.InMatch => Fail(StatusCodes.Status409Conflict, "You are already in a match."),
            JoinQueueResult.Penalized => Fail(StatusCodes.Status429TooManyRequests, "You are temporarily penalized."),
            JoinQueueResult.Suspended => Fail(StatusCodes.Status403Forbidden, "Your account is suspended."),
            _ => Fail(StatusCodes.Status404NotFound, "Player not found.")
        };
    }

    [HttpPost("leave")]
    public async Task<IActionResult> Leave()
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        var left = await queueService.LeaveAsync(playerId);
        return left
            ? Ok(new { message = "Left the queue." })
            : Fail(StatusCodes.Status409Conflict, "You are not in the queue.");
    }

    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        var status = await queueService.GetStatusAsync(playerId);
        return status is null
            ? Fail(StatusCodes.Status404NotFound, "You are not in the queue.")
            : Ok(status);
    }
}
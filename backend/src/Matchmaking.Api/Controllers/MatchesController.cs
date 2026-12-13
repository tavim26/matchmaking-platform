using Matchmaking.Api.Extensions;
using Matchmaking.Application.Matches;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[Authorize]
public class MatchesController(
    IMatchService matchService,
    IMatchAcceptanceService acceptanceService,
    IMatchResultService resultService) : ApiControllerBase
{
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        var match = await matchService.GetCurrentMatchAsync(playerId, cancellationToken);
        return match is null ? Fail(StatusCodes.Status404NotFound, "You are not in a match.") : Ok(match);
    }

    [HttpPost("{matchId:guid}/accept")]
    public async Task<IActionResult> Accept(Guid matchId, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        return ToResponse(await acceptanceService.AcceptAsync(matchId, playerId, cancellationToken));
    }

    [HttpPost("{matchId:guid}/decline")]
    public async Task<IActionResult> Decline(Guid matchId, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        return ToResponse(await acceptanceService.DeclineAsync(matchId, playerId, cancellationToken));
    }

    [HttpPost("{matchId:guid}/report")]
    public async Task<IActionResult> ReportScore(
        Guid matchId, ScoreRequest request, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        var result = await resultService.ReportScoreAsync(matchId, playerId, request, cancellationToken);
        return result switch
        {
            ReportResult.Recorded => Ok(new { message = "Report saved. Waiting for the other team." }),
            ReportResult.Completed => Ok(new { message = "Reports match. The match is completed." }),
            ReportResult.Disputed => Ok(new { message = "Reports differ. A moderator will decide the result." }),
            ReportResult.NotReportable => Fail(StatusCodes.Status409Conflict, "This match cannot be reported now."),
            ReportResult.AlreadyReported => Fail(StatusCodes.Status409Conflict, "Your team already reported the score."),
            ReportResult.NotCaptain => Fail(StatusCodes.Status403Forbidden, "Only the reporter of your team can report."),
            _ => Fail(StatusCodes.Status404NotFound, "Match not found.")
        };
    }

    private IActionResult ToResponse(RespondResult result) => result switch
    {
        RespondResult.Accepted => Ok(new { message = "Accepted. Waiting for the other players." }),
        RespondResult.MatchStarted => Ok(new { message = "All players accepted. The match has started." }),
        RespondResult.Declined => Ok(new { message = "You declined the match." }),
        RespondResult.NotPending => Fail(StatusCodes.Status409Conflict, "This match can no longer be answered."),
        _ => Fail(StatusCodes.Status404NotFound, "Match not found.")
    };
}
using Matchmaking.Api.Extensions;
using Matchmaking.Application.Moderation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[Authorize]
public class ReportsController(IReportService reportService) : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreatePlayerReportRequest request, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } reporterId)
            return Unauthorized();

        var result = await reportService.CreateAsync(reporterId, request, cancellationToken);
        return result switch
        {
            CreateReportResult.Created => StatusCode(
                StatusCodes.Status201Created, new { message = "Report submitted." }),
            CreateReportResult.PlayerNotFound or CreateReportResult.MatchNotFound =>
                Fail(StatusCodes.Status404NotFound, "Match or player not found."),
            CreateReportResult.SelfReport =>
                Fail(StatusCodes.Status400BadRequest, "You cannot report yourself."),
            CreateReportResult.NotParticipants =>
                Fail(StatusCodes.Status400BadRequest, "Both players must have played in this match."),
            CreateReportResult.MatchNotReportable =>
                Fail(StatusCodes.Status409Conflict, "This match can no longer be reported."),
            CreateReportResult.AlreadyReported =>
                Fail(StatusCodes.Status409Conflict, "You already reported this player for this match."),
            _ => Fail(StatusCodes.Status429TooManyRequests, "Daily report limit reached.")
        };
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } playerId)
            return Unauthorized();

        return Ok(await reportService.GetMineAsync(playerId, cancellationToken));
    }
}
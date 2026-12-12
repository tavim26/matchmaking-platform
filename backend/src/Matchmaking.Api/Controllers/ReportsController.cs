using Matchmaking.Application.Moderation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreatePlayerReportRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetPlayerId(out var reporterId))
            return Unauthorized();

        var result = await reportService.CreateAsync(reporterId, request, cancellationToken);
        return result switch
        {
            CreateReportResult.Created => StatusCode(
                StatusCodes.Status201Created, new { message = "Report submitted." }),
            CreateReportResult.PlayerNotFound or CreateReportResult.MatchNotFound => NotFound(
                new { message = "Match or player not found." }),
            CreateReportResult.SelfReport => BadRequest(new { message = "You cannot report yourself." }),
            CreateReportResult.NotParticipants => BadRequest(
                new { message = "Both players must have played in this match." }),
            CreateReportResult.MatchNotReportable => Conflict(
                new { message = "This match can no longer be reported." }),
            CreateReportResult.AlreadyReported => Conflict(
                new { message = "You already reported this player for this match." }),
            _ => StatusCode(StatusCodes.Status429TooManyRequests, new { message = "Daily report limit reached." })
        };
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetPlayerId(out var playerId))
            return Unauthorized();

        return Ok(await reportService.GetMineAsync(playerId, cancellationToken));
    }

    private bool TryGetPlayerId(out Guid playerId) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out playerId);
}
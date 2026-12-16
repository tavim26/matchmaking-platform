using Matchmaking.Api.Extensions;
using Matchmaking.Application.Matches;
using Matchmaking.Application.Moderation;
using Matchmaking.Domain.Constants;
using Matchmaking.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[Authorize(Roles = $"{Roles.Moderator},{Roles.Admin}")]
public class ModerationController(
    IMatchResultService resultService,
    IModerationCaseService caseService) : ApiControllerBase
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
            ResolveResult.NotDisputed => Fail(StatusCodes.Status409Conflict, "This match is not in dispute."),
            _ => Fail(StatusCodes.Status404NotFound, "Match not found.")
        };
    }

    [HttpGet("cases")]
    public async Task<IActionResult> GetCases(
        [FromQuery] CaseStatus status = CaseStatus.Open, CancellationToken cancellationToken = default) =>
        Ok(await caseService.GetCasesAsync(status, cancellationToken));

    [HttpGet("cases/{caseId:guid}")]
    public async Task<IActionResult> GetCase(Guid caseId, CancellationToken cancellationToken)
    {
        var details = await caseService.GetCaseAsync(caseId, cancellationToken);
        return details is null ? Fail(StatusCodes.Status404NotFound, "Case not found.") : Ok(details);
    }

    [HttpPost("cases/{caseId:guid}/resolve")]
    public async Task<IActionResult> ResolveCase(
        Guid caseId, ResolveCaseRequest request, CancellationToken cancellationToken)
    {
        if (User.GetPlayerId() is not { } moderatorId)
            return Unauthorized();

        var (result, sanction) = await caseService.ResolveAsync(caseId, moderatorId, request, cancellationToken);
        return result switch
        {
            ResolveCaseResult.Resolved => Ok(new
            {
                message = sanction is null ? "Case dismissed." : $"{sanction.Type} applied.",
                sanction
            }),
            ResolveCaseResult.ProtectedPlayer => Fail(StatusCodes.Status403Forbidden, "Moderators and admins cannot be sanctioned."),
            ResolveCaseResult.AlreadyResolved => Fail(StatusCodes.Status409Conflict, "This case is already resolved."),
            _ => Fail(StatusCodes.Status404NotFound, "Case not found.")
            
        };
    }
}
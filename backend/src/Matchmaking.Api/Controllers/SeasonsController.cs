using Matchmaking.Application.Seasons;
using Matchmaking.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

public class SeasonsController(ISeasonService seasonService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await seasonService.ListAsync(cancellationToken));

    [HttpGet("{seasonId:guid}/leaderboard")]
    public async Task<IActionResult> GetLeaderboard(
        Guid seasonId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await seasonService.GetLeaderboardAsync(seasonId, page, pageSize, search, cancellationToken);
        return result is null ? Fail(StatusCodes.Status404NotFound, "Season not found.") : Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(CreateSeasonRequest request, CancellationToken cancellationToken)
    {
        var (result, season) = await seasonService.CreateAsync(request, cancellationToken);
        return result switch
        {
            CreateSeasonResult.Created => Created($"/api/seasons/{season!.Id}/leaderboard", season),
            CreateSeasonResult.NameTaken => Fail(StatusCodes.Status409Conflict, "A season with this name already exists."),
            _ => Fail(StatusCodes.Status409Conflict, "The season overlaps an existing one.")
        };
    }
}
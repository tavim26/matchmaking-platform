using Matchmaking.Application.Seasons;
using Matchmaking.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeasonsController(ISeasonService seasonService) : ControllerBase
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
        return result is null ? NotFound(new { message = "Season not found." }) : Ok(result);
    }

    
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(CreateSeasonRequest request, CancellationToken cancellationToken)
    {
        var (result, season) = await seasonService.CreateAsync(request, cancellationToken);
        return result switch
        {
            CreateSeasonResult.Created => Created($"/api/seasons/{season!.Id}/leaderboard", season),
            CreateSeasonResult.NameTaken => Conflict(new { message = "A season with this name already exists." }),
            _ => Conflict(new { message = "The season overlaps an existing one." })
        };
    }
}
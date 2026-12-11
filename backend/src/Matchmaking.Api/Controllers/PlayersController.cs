using Matchmaking.Application.Players;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController(IPlayerService playerService) : ControllerBase
{
    
    [HttpGet("{username}")]
    public async Task<IActionResult> GetProfile(string username, CancellationToken cancellationToken)
    {
        var profile = await playerService.GetProfileAsync(username, cancellationToken);
        return profile is null ? NotFound(new { message = "Player not found." }) : Ok(profile);
    }
    
    
    [HttpGet("{username}/rating-history")]
    public async Task<IActionResult> GetRatingHistory(
        string username,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var result = await playerService.GetRatingHistoryAsync(username, limit, cancellationToken);
        return result is null ? NotFound(new { message = "Player not found." }) : Ok(result);
    }
    

    [HttpGet("leaderboard")]
    public async Task<IActionResult> GetLeaderboard(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await playerService.GetLeaderboardAsync(page, pageSize, search, cancellationToken);
        return Ok(result);
    }
    
    
    [HttpGet("{username}/matches")]
    public async Task<IActionResult> GetMatchHistory(
        string username,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await playerService.GetMatchHistoryAsync(username, page, pageSize, cancellationToken);
        return result is null ? NotFound(new { message = "Player not found." }) : Ok(result);
    }
}
namespace Matchmaking.Application.Players;

public interface IPlayerService
{
    Task<PlayerProfileDto?> GetProfileAsync(string username, CancellationToken cancellationToken);

    Task<PagedResult<LeaderboardEntryDto>> GetLeaderboardAsync(
        int page, int pageSize, string? search, CancellationToken cancellationToken);
}
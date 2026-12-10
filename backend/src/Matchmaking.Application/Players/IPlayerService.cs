namespace Matchmaking.Application.Players;

public interface IPlayerService
{
    Task<PlayerProfileDto?> GetProfileAsync(string username, CancellationToken cancellationToken);

    Task<PagedResult<LeaderboardEntryDto>> GetLeaderboardAsync(
        int page, int pageSize, string? search, CancellationToken cancellationToken);
    
    // Returns null when the player does not exist
    Task<PagedResult<MatchHistoryEntryDto>?> GetMatchHistoryAsync(
        string username, int page, int pageSize, CancellationToken cancellationToken);
    
    // Oldest first, ready for a chart. Returns null when the player does not exist
    Task<IReadOnlyList<RatingPointDto>?> GetRatingHistoryAsync(
        string username, int limit, CancellationToken cancellationToken);
}
using Matchmaking.Application.Players;

namespace Matchmaking.Application.Seasons;

public interface ISeasonService
{
    Task<(CreateSeasonResult Result, SeasonDto? Season)> CreateAsync(
        CreateSeasonRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<SeasonDto>> ListAsync(CancellationToken cancellationToken);

    // Returns null when the season does not exist
    Task<PagedResult<SeasonLeaderboardEntryDto>?> GetLeaderboardAsync(
        Guid seasonId, int page, int pageSize, string? search, CancellationToken cancellationToken);
}
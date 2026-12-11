namespace Matchmaking.Application.Seasons;

public static class SeasonRanking
{
    // Equal ratings share a rank (1, 2, 2, 4), like the general leaderboard
    public static IReadOnlyList<SeasonLeaderboardEntryDto> Rank(IEnumerable<SeasonStanding> standings)
    {
        var ordered = standings
            .OrderByDescending(s => s.Rating)
            .ThenBy(s => s.Username, StringComparer.Ordinal)
            .ToList();

        var result = new List<SeasonLeaderboardEntryDto>(ordered.Count);
        var rank = 0;
        int? previousRating = null;

        for (var i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].Rating != previousRating)
            {
                rank = i + 1;
                previousRating = ordered[i].Rating;
            }

            result.Add(new SeasonLeaderboardEntryDto(
                rank, ordered[i].Username, ordered[i].Rating, ordered[i].MatchesPlayed));
        }

        return result;
    }
}
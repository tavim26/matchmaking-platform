namespace Matchmaking.Application.Seasons;

public record CreateSeasonRequest(string Name, DateTime StartsAt, DateTime EndsAt);

public record SeasonDto(Guid Id, string Name, DateTime StartsAt, DateTime EndsAt, bool IsCurrent);

public record SeasonLeaderboardEntryDto(int Rank, string Username, int Rating, int MatchesPlayed);

public record SeasonStanding(string Username, int Rating, int MatchesPlayed);

public enum CreateSeasonResult
{
    Created,
    NameTaken,
    Overlaps
}
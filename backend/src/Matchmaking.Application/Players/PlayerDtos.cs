using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Players;

public record PlayerProfileDto(
    Guid Id,
    string Username,
    int Rating,
    int Rank,
    DateTime CreatedAt,
    int MatchesPlayed,
    int Wins,
    double WinRate);

public record RatingPointDto(DateTime At, int Rating, int Change, GameMode Mode);

public record LeaderboardEntryDto(int Rank, string Username, int Rating);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record MatchHistoryEntryDto(
    Guid MatchId,
    GameMode Mode,
    DateTime PlayedAt,
    bool Won,
    int TeamScore,
    int OpponentScore,
    int? RatingChange);
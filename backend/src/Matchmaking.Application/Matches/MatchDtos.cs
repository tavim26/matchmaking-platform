using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matches;

public record MatchPlayerDto(string Username, int Rating, bool? Accepted);

public record CurrentMatchDto(
    Guid MatchId,
    GameMode Mode,
    MatchStatus Status,
    DateTime? AcceptDeadline,
    Team YourTeam,
    IReadOnlyList<MatchPlayerDto> Team1,
    IReadOnlyList<MatchPlayerDto> Team2);

public enum RespondResult
{
    Accepted,
    MatchStarted,
    Declined,
    NotFound,
    NotPending
}
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matches;

public record ScoreRequest(int Team1Score, int Team2Score);

public record ScoreReportDto(Team Team, string ReportedBy, int Team1Score, int Team2Score, DateTime CreatedAt);

public record DisputeDto(
    Guid MatchId,
    GameMode Mode,
    DateTime CreatedAt,
    IReadOnlyList<ScoreReportDto> Reports,
    IReadOnlyList<string> Team1,
    IReadOnlyList<string> Team2);

public enum ReportResult
{
    Recorded,
    Completed,
    Disputed,
    NotFound,
    NotReportable,
    NotCaptain,
    AlreadyReported
}

public enum ResolveResult
{
    Resolved,
    NotFound,
    NotDisputed
}
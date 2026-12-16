using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Moderation;

public record CaseSummaryDto(Guid Id, string Username, DateTime CreatedAt, int ReportCount, int DistinctReporters);

public record CasePlayerDto(string Username, int Rating, int MatchesPlayed, int Wins, bool IsBanned, DateTime? SuspendedUntil);

public record CaseReportDto(string Reporter, ReportCategory Category, string Description, Guid MatchId, DateTime CreatedAt);

public record CaseMatchDto(Guid MatchId, GameMode Mode, MatchStatus Status, int? Team1Score, int? Team2Score, DateTime? CompletedAt);

public record SanctionDto(SanctionType Type, string Reason, DateTime CreatedAt, DateTime? ExpiresAt);

public record SuggestedSanctionDto(SanctionType Type, int? SuspensionHours);

public record CaseDetailsDto(
    Guid Id,
    CaseStatus Status,
    DateTime CreatedAt,
    CasePlayerDto Player,
    IReadOnlyList<CaseReportDto> Reports,
    IReadOnlyList<CaseMatchDto> Matches,
    IReadOnlyList<SanctionDto> PreviousSanctions,
    SuggestedSanctionDto Suggested);

// A null Sanction dismisses the case without punishing anyone
public record ResolveCaseRequest(SanctionType? Sanction, int? SuspensionHours, string Note);

public enum ResolveCaseResult
{
    Resolved,
    NotFound,
    AlreadyResolved,
    ProtectedPlayer
}


using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Moderation;

public record CreatePlayerReportRequest(
    Guid MatchId, string ReportedUsername, ReportCategory Category, string Description);

public record MyReportDto(
    Guid Id,
    Guid MatchId,
    string ReportedUsername,
    ReportCategory Category,
    string Description,
    DateTime CreatedAt);

public record MyReportsDto(int UsedToday, int DailyLimit, IReadOnlyList<MyReportDto> Items);

public enum CreateReportResult
{
    Created,
    PlayerNotFound,
    MatchNotFound,
    SelfReport,
    NotParticipants,
    MatchNotReportable,
    AlreadyReported,
    DailyLimitReached
}
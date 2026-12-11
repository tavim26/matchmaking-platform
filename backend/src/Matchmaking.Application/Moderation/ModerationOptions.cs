namespace Matchmaking.Application.Moderation;

public class ModerationOptions
{
    public int DailyReportLimit { get; init; } = 5;
    public int ReportWindowHours { get; init; } = 24;
}
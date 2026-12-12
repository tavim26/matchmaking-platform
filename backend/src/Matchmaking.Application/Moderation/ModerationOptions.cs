namespace Matchmaking.Application.Moderation;

public class ModerationOptions
{
    public int DailyReportLimit { get; init; } = 5;
    public int ReportWindowHours { get; init; } = 24;
    // Different players who must report the same player to open a case
    public int CaseThreshold { get; init; } = 3;
    
    public int CaseWindowHours { get; init; } = 168;
}
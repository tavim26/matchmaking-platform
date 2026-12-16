namespace Matchmaking.Application.Matching;

public class MatchmakingOptions
{
    public int BaseRatingWindow { get; init; } = 100;
    public int WindowGrowthPerSecond { get; init; } = 10;
    public int MaxRatingWindow { get; init; } = 1000;
    public int CycleIntervalSeconds { get; init; } = 3;
    public int AcceptTimeoutSeconds { get; init; } = 20;
    public int PenaltySeconds { get; init; } = 60;
    public int ExpiryCheckIntervalSeconds { get; init; } = 1;
    public int ReportTimeoutMinutes { get; init; } = 30;
    public int ReportCheckIntervalSeconds { get; init; } = 30;
    
    public int LockReconcileIntervalMinutes { get; init; } = 5;

    public int WindowFor(TimeSpan waited) =>
        (int)Math.Min(
            BaseRatingWindow + Math.Max(waited.TotalSeconds, 0) * WindowGrowthPerSecond,
            MaxRatingWindow);
}
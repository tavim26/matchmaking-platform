using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class MatchReport
{
    public Guid MatchId { get; set; }
    public Match Match { get; set; } = null!;

    // The team of the reporting player; there is one report per team
    public Team Team { get; set; }

    public Guid ReportedByPlayerId { get; set; }
    public Player ReportedBy { get; set; } = null!;

    public int Team1Score { get; set; }
    public int Team2Score { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
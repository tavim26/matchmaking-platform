using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class PlayerReport
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ReporterId { get; set; }
    public Player Reporter { get; set; } = null!;

    public Guid ReportedPlayerId { get; set; }
    public Player ReportedPlayer { get; set; } = null!;

    public Guid MatchId { get; set; }
    public Match Match { get; set; } = null!;

    public ReportCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
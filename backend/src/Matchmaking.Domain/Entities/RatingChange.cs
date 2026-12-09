using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class RatingChange
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public Guid MatchId { get; set; }
    public GameMode Mode { get; set; }
    public int RatingBefore { get; set; }
    public int RatingAfter { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
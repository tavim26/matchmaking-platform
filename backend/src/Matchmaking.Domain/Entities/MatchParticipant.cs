using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class MatchParticipant
{
    public Guid MatchId { get; set; }
    public Match Match { get; set; } = null!;

    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public Team Team { get; set; }

    // null = no answer yet, true = accepted, false = declined
    public bool? Accepted { get; set; }

    // Snapshot used for team balancing and later for Elo
    public int RatingAtStart { get; set; }
    
    // When the player originally joined the queue, used to give priority after a cancelled match
    public DateTime QueueJoinedAt { get; set; }
}
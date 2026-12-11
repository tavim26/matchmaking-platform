using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class Match
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public GameMode Mode { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.PendingAcceptance;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptDeadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? Team1Score { get; set; }
    public int? Team2Score { get; set; }
    public Team? WinnerTeam { get; set; }

    public List<MatchParticipant> Participants { get; set; } = [];
    
    public List<MatchReport> Reports { get; set; } = [];
}
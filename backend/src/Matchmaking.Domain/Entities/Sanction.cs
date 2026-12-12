using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class Sanction
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public SanctionType Type { get; set; }
    public string Reason { get; set; } = string.Empty;

    public Guid IssuedById { get; set; }
    public Player IssuedBy { get; set; } = null!;

    public Guid? CaseId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Only set for suspensions
    public DateTime? ExpiresAt { get; set; }
}
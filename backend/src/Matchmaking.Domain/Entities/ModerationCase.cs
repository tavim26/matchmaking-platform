using Matchmaking.Domain.Enums;

namespace Matchmaking.Domain.Entities;

public class ModerationCase
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public CaseStatus Status { get; set; } = CaseStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Reports made from this moment on belong to the case
    public DateTime ReportsFrom { get; set; }

    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
}
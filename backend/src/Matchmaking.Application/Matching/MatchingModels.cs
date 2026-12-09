namespace Matchmaking.Application.Matching;

public record QueuedPlayer(Guid PlayerId, int Rating, DateTime JoinedAtUtc);

public record MatchProposal(IReadOnlyList<QueuedPlayer> Team1, IReadOnlyList<QueuedPlayer> Team2)
{
    public double Team1Average => Team1.Average(p => p.Rating);
    public double Team2Average => Team2.Average(p => p.Rating);
}
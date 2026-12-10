using Matchmaking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Player> Players { get; }
    DbSet<Match> Matches { get; }
    DbSet<MatchParticipant> MatchParticipants { get; }
    DbSet<RatingChange> RatingChanges { get; }
    DbSet<MatchReport> MatchReports { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
using Matchmaking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Matchmaking.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Player> Players { get; }
    DbSet<Match> Matches { get; }
    DbSet<MatchParticipant> MatchParticipants { get; }
    DbSet<RatingChange> RatingChanges { get; }
    DbSet<MatchReport> MatchReports { get; }
    DbSet<Season> Seasons { get; }
    DbSet<PlayerReport> PlayerReports { get; }
    DbSet<ModerationCase> ModerationCases { get; }
    DbSet<Sanction> Sanctions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
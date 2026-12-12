using Matchmaking.Application.Abstractions;
using Matchmaking.Domain.Entities;
using Matchmaking.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Matchmaking.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IAppDbContext
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchParticipant> MatchParticipants => Set<MatchParticipant>();
    public DbSet<RatingChange> RatingChanges => Set<RatingChange>();
    public DbSet<MatchReport> MatchReports => Set<MatchReport>();
    public DbSet<Season> Seasons => Set<Season>();
    public DbSet<PlayerReport> PlayerReports => Set<PlayerReport>();
    public DbSet<ModerationCase> ModerationCases => Set<ModerationCase>();
    public DbSet<Sanction> Sanctions => Set<Sanction>();
    
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        Database.BeginTransactionAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configures the Identity tables
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(e =>
        {
            e.HasIndex(p => p.Username).IsUnique();
            e.HasIndex(p => p.Email).IsUnique();
            e.HasIndex(p => p.Rating); // speeds up leaderboard queries
            e.Property(p => p.Username).HasMaxLength(32);
            e.Property(p => p.Email).HasMaxLength(256);
        });
        
        modelBuilder.Entity<Match>(e =>
        {
            e.Property(m => m.Mode).HasConversion<string>().HasMaxLength(32);
            e.Property(m => m.Status).HasConversion<string>().HasMaxLength(32);
            e.Property(m => m.WinnerTeam).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(m => m.Status);
            e.HasMany(m => m.Participants)
                .WithOne(p => p.Match)
                .HasForeignKey(p => p.MatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MatchParticipant>(e =>
        {
            e.HasKey(p => new { p.MatchId, p.PlayerId });
            e.Property(p => p.Team).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(p => p.PlayerId);
            e.HasOne(p => p.Player)
                .WithMany()
                .HasForeignKey(p => p.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RatingChange>(e =>
        {
            e.Property(r => r.Mode).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(r => new { r.PlayerId, r.CreatedAt });
            // A player gets at most one rating change per match
            e.HasIndex(r => new { r.PlayerId, r.MatchId }).IsUnique();
            e.HasOne<Player>().WithMany().HasForeignKey(r => r.PlayerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Match>().WithMany().HasForeignKey(r => r.MatchId).OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<MatchReport>(e =>
        {
            // One report per team and match
            e.HasKey(r => new { r.MatchId, r.Team });
            e.Property(r => r.Team).HasConversion<string>().HasMaxLength(32);
            e.HasOne(r => r.Match)
                .WithMany(m => m.Reports)
                .HasForeignKey(r => r.MatchId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.ReportedBy)
                .WithMany()
                .HasForeignKey(r => r.ReportedByPlayerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        
        modelBuilder.Entity<Season>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(64);
            e.HasIndex(s => s.Name).IsUnique();
            e.HasIndex(s => s.StartsAt);
        });
        
        modelBuilder.Entity<PlayerReport>(e =>
        {
            e.Property(r => r.Category).HasConversion<string>().HasMaxLength(32);
            e.Property(r => r.Description).HasMaxLength(500);

            // A player can report another player once per match
            e.HasIndex(r => new { r.ReporterId, r.ReportedPlayerId, r.MatchId }).IsUnique();
            // Daily limit check and, in the next step, the moderation threshold
            e.HasIndex(r => new { r.ReporterId, r.CreatedAt });
            e.HasIndex(r => new { r.ReportedPlayerId, r.CreatedAt });

            e.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.ReportedPlayer).WithMany().HasForeignKey(r => r.ReportedPlayerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Match).WithMany().HasForeignKey(r => r.MatchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        
        modelBuilder.Entity<ModerationCase>(e =>
        {
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);

            // At most one open case per player, even when two reports arrive at the same time
            e.HasIndex(c => c.PlayerId).IsUnique().HasFilter("\"Status\" = 'Open'");
            e.HasIndex(c => new { c.Status, c.CreatedAt });

            e.HasOne(c => c.Player).WithMany().HasForeignKey(c => c.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Sanction>(e =>
        {
            e.Property(s => s.Type).HasConversion<string>().HasMaxLength(32);
            e.Property(s => s.Reason).HasMaxLength(500);
            e.HasIndex(s => new { s.PlayerId, s.CreatedAt });

            e.HasOne(s => s.Player).WithMany().HasForeignKey(s => s.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.IssuedBy).WithMany().HasForeignKey(s => s.IssuedById)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ModerationCase>().WithMany().HasForeignKey(s => s.CaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
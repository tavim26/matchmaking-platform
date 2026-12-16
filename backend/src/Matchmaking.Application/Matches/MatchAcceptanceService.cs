using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Matching;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Queue;
using Matchmaking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Matches;

public class MatchAcceptanceService(
    IAppDbContext db,
    IMatchmakingQueue queue,
    IMatchNotifier notifier,
    MatchmakingOptions options) : IMatchAcceptanceService
{
    public async Task<RespondResult> AcceptAsync(Guid matchId, Guid playerId, CancellationToken cancellationToken)
    {
        if (!await IsParticipantAsync(matchId, playerId, cancellationToken))
            return RespondResult.NotFound;

        if (!await TryAnswerAsync(matchId, playerId, accepted: true, cancellationToken))
            return RespondResult.NotPending;

        // The match starts when nobody is left who has not accepted. The status condition lets
        // exactly one caller win, even if the last players accept at the same moment.
        var started = await db.Matches
            .Where(m => m.Id == matchId
                        && m.Status == MatchStatus.PendingAcceptance
                        && !m.Participants.Any(p => p.Accepted != true))
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.InProgress), cancellationToken);

        if (started == 0)
            return RespondResult.Accepted;

        var playerIds = await db.MatchParticipants
            .Where(p => p.MatchId == matchId)
            .Select(p => p.PlayerId)
            .ToListAsync(cancellationToken);

        foreach (var id in playerIds)
            await notifier.MatchStartedAsync(id, matchId);

        return RespondResult.MatchStarted;
    }

    public async Task<RespondResult> DeclineAsync(Guid matchId, Guid playerId, CancellationToken cancellationToken)
    {
        if (!await IsParticipantAsync(matchId, playerId, cancellationToken))
            return RespondResult.NotFound;

        if (!await TryAnswerAsync(matchId, playerId, accepted: false, cancellationToken))
            return RespondResult.NotPending;

        await CancelAsync(matchId, expired: false, cancellationToken);
        return RespondResult.Declined;
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var overdue = await db.Matches
            .AsNoTracking()
            .Where(m => m.Status == MatchStatus.PendingAcceptance && m.AcceptDeadline < now)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        foreach (var matchId in overdue)
            await CancelAsync(matchId, expired: true, cancellationToken);

        return overdue.Count;
    }

    private Task<bool> IsParticipantAsync(Guid matchId, Guid playerId, CancellationToken cancellationToken) => db.MatchParticipants.AnyAsync(p => p.MatchId == matchId && p.PlayerId == playerId, cancellationToken);

    // Records the answer only if the player has not answered yet and the match is still open
    private async Task<bool> TryAnswerAsync(
        Guid matchId, Guid playerId, bool accepted, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var updated = await db.MatchParticipants
            .Where(p => p.MatchId == matchId
                        && p.PlayerId == playerId
                        && p.Accepted == null
                        && db.Matches.Any(m => m.Id == matchId
                                               && m.Status == MatchStatus.PendingAcceptance
                                               && m.AcceptDeadline > now))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Accepted, accepted), cancellationToken);

        return updated > 0;
    }

    
    
    private async Task CancelAsync(Guid matchId, bool expired, CancellationToken cancellationToken)
    {
        // Only the caller that flips the status handles the cancellation, so it runs exactly once
        var cancelled = await db.Matches
            .Where(m => m.Id == matchId && m.Status == MatchStatus.PendingAcceptance)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Cancelled), cancellationToken);

        if (cancelled == 0)
            return;

        var match = await db.Matches
            .AsNoTracking()
            .Where(m => m.Id == matchId)
            .Select(m => new
            {
                m.Mode,
                Participants = m.Participants
                    .Select(p => new { p.PlayerId, p.Accepted, p.RatingAtStart, p.QueueJoinedAt })
                    .ToList()
            })
            .FirstAsync(cancellationToken);

        // Who declined is always penalized; on expiry so is everyone who stayed silent
        var offenders = match.Participants
            .Where(p => p.Accepted == false || (expired && p.Accepted == null))
            .ToList();
        var others = match.Participants.Except(offenders).ToList();

        if (offenders.Count > 0)
        {
            await queue.PenalizeAsync(
                offenders.Select(p => p.PlayerId).ToList(),
                TimeSpan.FromSeconds(options.PenaltySeconds));
        }

        // A player banned or suspended while the match was pending must not go back to the queue
        var now = DateTime.UtcNow;
        var otherIds = others.Select(p => p.PlayerId).ToList();
        var blocked = (await db.Players
                .AsNoTracking()
                .Where(p => otherIds.Contains(p.Id) && (p.IsBanned || p.SuspendedUntil > now))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var requeue = others.Where(p => !blocked.Contains(p.PlayerId)).ToList();

        // Keeping the original join time puts them ahead of newer players
        if (requeue.Count > 0)
        {
            await queue.RequeueAsync(
                requeue.Select(p => new QueuedPlayer(p.PlayerId, p.RatingAtStart, p.QueueJoinedAt)).ToList(),
                match.Mode);
        }

        if (blocked.Count > 0)
            await queue.ReleaseMatchLocksAsync(blocked.ToList(), matchId);

        foreach (var offender in offenders)
            await notifier.MatchCancelledAsync(offender.PlayerId, new MatchCancelledDto(matchId, false, true));

        foreach (var other in others)
        {
            await notifier.MatchCancelledAsync(
                other.PlayerId, new MatchCancelledDto(matchId, !blocked.Contains(other.PlayerId), false));
        }
    }
}
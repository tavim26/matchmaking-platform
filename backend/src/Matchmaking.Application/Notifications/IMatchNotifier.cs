using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Notifications;

public record MatchFoundDto(Guid MatchId, GameMode Mode, DateTime AcceptDeadline, Team YourTeam);

public interface IMatchNotifier
{
    Task MatchFoundAsync(Guid playerId, MatchFoundDto match);
}
using Matchmaking.Application.Moderation;

namespace Matchmaking.Application.Notifications;

public interface IModerationNotifier
{
    Task SanctionReceivedAsync(Guid playerId, SanctionDto sanction);
}
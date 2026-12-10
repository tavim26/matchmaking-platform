using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Matching;

public interface IMatchmakingService
{
    // Runs one matchmaking pass for a mode and returns how many matches were created
    Task<int> RunCycleAsync(GameMode mode, CancellationToken cancellationToken);
}
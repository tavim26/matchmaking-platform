using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Moderation;

public static class SanctionLadder
{
    // Progressive sanctions: a warning first, then longer suspensions, then a ban
    public static SuggestedSanctionDto Suggest(int previousSanctions) => previousSanctions switch
    {
        0 => new SuggestedSanctionDto(SanctionType.Warning, null),
        1 => new SuggestedSanctionDto(SanctionType.Suspension, 24),
        2 => new SuggestedSanctionDto(SanctionType.Suspension, 168),
        _ => new SuggestedSanctionDto(SanctionType.Ban, null)
    };
}
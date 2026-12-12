using Matchmaking.Application.Moderation;
using Matchmaking.Domain.Enums;
using Xunit;

namespace Matchmaking.UnitTests.Moderation;

public class SanctionLadderTests
{
    [Theory]
    [InlineData(0, SanctionType.Warning, null)]
    [InlineData(1, SanctionType.Suspension, 24)]
    [InlineData(2, SanctionType.Suspension, 168)]
    [InlineData(3, SanctionType.Ban, null)]
    [InlineData(10, SanctionType.Ban, null)]
    public void Sanctions_escalate_with_the_number_of_previous_sanctions(
        int previous, SanctionType expectedType, int? expectedHours)
    {
        var suggestion = SanctionLadder.Suggest(previous);

        Assert.Equal(expectedType, suggestion.Type);
        Assert.Equal(expectedHours, suggestion.SuspensionHours);
    }
}
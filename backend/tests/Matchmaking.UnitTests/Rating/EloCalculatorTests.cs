using Matchmaking.Application.Rating;
using Matchmaking.Domain.Enums;
using Xunit;

namespace Matchmaking.UnitTests.Rating;

public class EloCalculatorTests
{
    [Fact]
    public void Equal_teams_exchange_half_of_the_k_factor()
    {
        var result = EloCalculator.Calculate(1000, 1000, Team.Team1);

        Assert.Equal(16, result.Team1Delta);
        Assert.Equal(-16, result.Team2Delta);
    }

    [Fact]
    public void Winner_can_be_the_second_team()
    {
        var result = EloCalculator.Calculate(1000, 1000, Team.Team2);

        Assert.Equal(-16, result.Team1Delta);
        Assert.Equal(16, result.Team2Delta);
    }

    [Fact]
    public void Beating_a_stronger_team_gives_more_than_beating_a_weaker_one()
    {
        var favoriteWins = EloCalculator.Calculate(1400, 1000, Team.Team1);
        var underdogWins = EloCalculator.Calculate(1000, 1400, Team.Team1);

        Assert.Equal(3, favoriteWins.Team1Delta);
        Assert.Equal(29, underdogWins.Team1Delta);
    }

    [Theory]
    [InlineData(1000, 1000)]
    [InlineData(1500, 900)]
    [InlineData(800, 2100)]
    [InlineData(1234.5, 1199.5)]
    public void Rating_changes_always_sum_to_zero(double team1, double team2)
    {
        foreach (var winner in new[] { Team.Team1, Team.Team2 })
        {
            var result = EloCalculator.Calculate(team1, team2, winner);
            Assert.Equal(0, result.Team1Delta + result.Team2Delta);
        }
    }
}
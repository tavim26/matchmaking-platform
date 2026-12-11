using Matchmaking.Application.Seasons;
using Xunit;

namespace Matchmaking.UnitTests.Seasons;

public class SeasonRankingTests
{
    private static SeasonStanding Standing(string name, int rating) => new(name, rating, 1);

    [Fact]
    public void Players_are_ordered_by_rating_then_by_name()
    {
        var result = SeasonRanking.Rank([Standing("bob", 1000), Standing("alice", 1000), Standing("carl", 1100)]);

        Assert.Equal(new[] { "carl", "alice", "bob" }, result.Select(e => e.Username));
    }

    [Fact]
    public void Equal_ratings_share_a_rank()
    {
        var result = SeasonRanking.Rank(
            [Standing("a", 1100), Standing("b", 1050), Standing("c", 1050), Standing("d", 1000)]);

        Assert.Equal(new[] { 1, 2, 2, 4 }, result.Select(e => e.Rank));
    }

    [Fact]
    public void An_empty_season_has_an_empty_leaderboard()
    {
        Assert.Empty(SeasonRanking.Rank([]));
    }
}
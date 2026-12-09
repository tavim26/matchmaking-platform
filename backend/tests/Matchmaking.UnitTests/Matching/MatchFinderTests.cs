using Matchmaking.Application.Matching;
using Matchmaking.Domain.Enums;
using Xunit;

namespace Matchmaking.UnitTests.Matching;

public class MatchFinderTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly MatchFinder _finder = new(new MatchmakingOptions());

    private static QueuedPlayer Player(int rating, int waitedSeconds) =>
        new(Guid.NewGuid(), rating, Now.AddSeconds(-waitedSeconds));

    private static IEnumerable<Guid> Ids(MatchProposal proposal) =>
        proposal.Team1.Concat(proposal.Team2).Select(p => p.PlayerId);

    [Fact]
    public void OneVsOne_matches_players_with_close_ratings()
    {
        var queue = new[] { Player(1000, 0), Player(1050, 0) };

        var result = _finder.FindMatches(queue, GameMode.OneVsOne, Now);

        var match = Assert.Single(result);
        Assert.Single(match.Team1);
        Assert.Single(match.Team2);
    }

    [Fact]
    public void Players_far_apart_are_not_matched_right_after_joining()
    {
        var queue = new[] { Player(1000, 0), Player(1500, 0) };

        Assert.Empty(_finder.FindMatches(queue, GameMode.OneVsOne, Now));
    }

    [Fact]
    public void Rating_window_grows_with_waiting_time()
    {
        var queue = new[] { Player(1000, 0), Player(1500, 60) };

        Assert.Single(_finder.FindMatches(queue, GameMode.OneVsOne, Now));
    }

    [Fact]
    public void Rating_window_is_capped()
    {
        var queue = new[] { Player(1000, 10_000), Player(3000, 10_000) };

        Assert.Empty(_finder.FindMatches(queue, GameMode.OneVsOne, Now));
    }

    [Fact]
    public void Longest_waiting_player_is_paired_with_the_closest_rating()
    {
        var oldest = Player(1000, 10);
        var close = Player(1020, 0);
        var farther = Player(1090, 0);

        var result = _finder.FindMatches([oldest, farther, close], GameMode.OneVsOne, Now);

        var match = Assert.Single(result);
        Assert.Equal(
            new[] { oldest.PlayerId, close.PlayerId }.Order(),
            Ids(match).Order());
    }

    [Fact]
    public void A_player_is_never_placed_in_two_matches()
    {
        var queue = new[] { Player(1000, 0), Player(1010, 0), Player(2000, 0), Player(2010, 0) };

        var result = _finder.FindMatches(queue, GameMode.OneVsOne, Now);

        Assert.Equal(2, result.Count);
        var ids = result.SelectMany(Ids).ToList();
        Assert.Equal(4, ids.Distinct().Count());
    }

    [Fact]
    public void FiveVsFive_needs_ten_players()
    {
        var queue = Enumerable.Range(0, 9).Select(i => Player(1000 + i * 10, 0)).ToList();

        Assert.Empty(_finder.FindMatches(queue, GameMode.FiveVsFive, Now));
    }

    [Fact]
    public void FiveVsFive_splits_teams_with_nearly_equal_average_rating()
    {
        var queue = Enumerable.Range(0, 10).Select(i => Player(600 + i * 100, 120)).ToList();

        var result = _finder.FindMatches(queue, GameMode.FiveVsFive, Now);

        var match = Assert.Single(result);
        Assert.Equal(5, match.Team1.Count);
        Assert.Equal(5, match.Team2.Count);
        Assert.Equal(10, Ids(match).Distinct().Count());
        Assert.InRange(Math.Abs(match.Team1Average - match.Team2Average), 0, 20);
    }
}
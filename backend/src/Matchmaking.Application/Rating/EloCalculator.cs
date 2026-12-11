using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Rating;

public record EloResult(int Team1Delta, int Team2Delta);

public static class EloCalculator
{
    public const int KFactor = 32;

    // Teams are compared by their average rating; every player of a team gets the same change
    public static EloResult Calculate(double team1Average, double team2Average, Team winner)
    {
        var expected1 = 1.0 / (1.0 + Math.Pow(10, (team2Average - team1Average) / 400.0));
        var actual1 = winner == Team.Team1 ? 1.0 : 0.0;

        var delta1 = (int)Math.Round(KFactor * (actual1 - expected1), MidpointRounding.AwayFromZero);

        // Teams have the same size, so what one team gains the other loses
        return new EloResult(delta1, -delta1);
    }
}
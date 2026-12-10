namespace Matchmaking.Domain.Enums;

public static class GameModeExtensions
{
    public static int PlayersPerMatch(this GameMode mode) => mode switch
    {
        GameMode.OneVsOne => 2,
        GameMode.FiveVsFive => 10,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };
}
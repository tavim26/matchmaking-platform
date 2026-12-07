namespace Matchmaking.Domain.Constants;

public static class Roles
{
    public const string Player = "Player";
    public const string Moderator = "Moderator";
    public const string Admin = "Admin";

    public static readonly string[] All = [Player, Moderator, Admin];
}
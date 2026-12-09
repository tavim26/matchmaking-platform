using Microsoft.AspNetCore.SignalR;

namespace Matchmaking.Api.Hubs;

// Identifies SignalR users by the "sub" claim of the JWT
public class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User.FindFirst("sub")?.Value;
}
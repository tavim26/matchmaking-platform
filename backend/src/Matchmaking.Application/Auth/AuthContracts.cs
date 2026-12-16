namespace Matchmaking.Application.Auth;

public record RegisterRequest(string Username, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record RegisterResponse(Guid Id, string Username);
public record LoginResponse(string Token);

public enum PromoteResult
{
    Promoted,
    AlreadyModerator,
    NotFound
}

public enum UnbanResult
{
    Unbanned,
    NotBanned,
    NotFound
}

public record AuthResult<T>(T? Value, IReadOnlyList<string> Errors)
{
    public bool Succeeded => Errors.Count == 0;
    public static AuthResult<T> Success(T value) => new(value, []);
    public static AuthResult<T> Failure(params string[] errors) => new(default, errors);
}
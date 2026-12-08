namespace Matchmaking.Application.Auth;

public interface IIdentityService
{
    Task<AuthResult<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResult<LoginResponse>> LoginAsync(LoginRequest request);
    Task<PromoteResult> PromoteToModeratorAsync(string username);
}
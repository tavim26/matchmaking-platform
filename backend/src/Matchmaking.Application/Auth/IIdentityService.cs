namespace Matchmaking.Application.Auth;

public interface IIdentityService
{
    Task<AuthResult<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResult<LoginResponse>> LoginAsync(LoginRequest request);
    Task<PromoteResult> PromoteToModeratorAsync(string username);
    Task<bool> IsStaffAsync(Guid userId);
    Task<UnbanResult> UnbanAsync(string username);
}
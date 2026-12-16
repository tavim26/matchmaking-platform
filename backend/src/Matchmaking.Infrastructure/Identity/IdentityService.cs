using Matchmaking.Application.Auth;
using Matchmaking.Domain.Constants;
using Matchmaking.Domain.Entities;
using Matchmaking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Matchmaking.Infrastructure.Identity;

public class IdentityService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtTokenService tokenService,
    AppDbContext db,
    ILogger<IdentityService> logger) : IIdentityService
{
    private const string InvalidCredentials = "Invalid email or password.";

    
    public async Task<AuthResult<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser { UserName = request.Username, Email = request.Email };

        // Identity user, role and Player are saved together or not at all
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return AuthResult<RegisterResponse>.Failure(created.Errors.Select(e => e.Description).ToArray());

        var roleAdded = await userManager.AddToRoleAsync(user, Roles.Player);
        if (!roleAdded.Succeeded)
            throw new InvalidOperationException($"Could not assign the {Roles.Player} role.");

        db.Players.Add(new Player { Id = user.Id, Username = request.Username, Email = request.Email });
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Player {Username} registered", request.Username);
        return AuthResult<RegisterResponse>.Success(new RegisterResponse(user.Id, request.Username));
    }

    
    public async Task<AuthResult<LoginResponse>> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return AuthResult<LoginResponse>.Failure(InvalidCredentials);

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
            logger.LogWarning("Account {UserId} is locked out", user.Id);
        if (!result.Succeeded)
            return AuthResult<LoginResponse>.Failure(InvalidCredentials);
        
        var isBanned = await db.Players
            .AsNoTracking()
            .Where(p => p.Id == user.Id)
            .Select(p => p.IsBanned)
            .FirstOrDefaultAsync();
        if (isBanned)
        {
            logger.LogInformation("Banned account {UserId} tried to log in", user.Id);
            return AuthResult<LoginResponse>.Failure("This account is banned.");
        }

        var roles = await userManager.GetRolesAsync(user);
        return AuthResult<LoginResponse>.Success(new LoginResponse(tokenService.CreateToken(user, roles)));
    }

    
    public async Task<PromoteResult> PromoteToModeratorAsync(string username)
    {
        var user = await userManager.FindByNameAsync(username);
        if (user is null)
            return PromoteResult.NotFound;

        if (await userManager.IsInRoleAsync(user, Roles.Moderator))
            return PromoteResult.AlreadyModerator;

        var result = await userManager.AddToRoleAsync(user, Roles.Moderator);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not promote {username} to moderator.");

        logger.LogInformation("{Username} promoted to moderator", user.UserName);
        return PromoteResult.Promoted;
    }
    
    public async Task<bool> IsStaffAsync(Guid userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return false;

        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(Roles.Moderator) || roles.Contains(Roles.Admin);
    }

    public async Task<UnbanResult> UnbanAsync(string username)
    {
        var player = await db.Players
            .AsNoTracking()
            .Where(p => p.Username == username)
            .Select(p => new { p.Id, p.IsBanned })
            .FirstOrDefaultAsync();

        if (player is null)
            return UnbanResult.NotFound;
        if (!player.IsBanned)
            return UnbanResult.NotBanned;

        await db.Players
            .Where(p => p.Id == player.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsBanned, false));

        logger.LogInformation("{Username} was unbanned", username);
        return UnbanResult.Unbanned;
    }
}
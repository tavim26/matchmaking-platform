using System.ComponentModel.DataAnnotations;
using Matchmaking.Domain.Constants;
using Matchmaking.Domain.Entities;
using Matchmaking.Infrastructure.Identity;
using Matchmaking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

public record RegisterRequest(
    [Required, StringLength(32, MinimumLength = 3)] string Username,
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);


[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtTokenService tokenService,
    AppDbContext db) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Username, Email = request.Email };

        // One transaction: either the Identity user, its role and the Player are saved, or nothing
        await using var transaction = await db.Database.BeginTransactionAsync();

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        await userManager.AddToRoleAsync(user, Roles.Player);

        db.Players.Add(new Player
        {
            Id = user.Id,
            Username = request.Username,
            Email = request.Email
        });
        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new { user.Id, request.Username });
    }
    
    

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized(new { message = "Invalid email or password." });

        // lockoutOnFailure counts failed attempts and locks the account after too many
        var result = await signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { message = "Invalid email or password." });

        var roles = await userManager.GetRolesAsync(user);
        return Ok(new { token = tokenService.CreateToken(user, roles) });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirst("sub")?.Value,
        username = User.Identity?.Name
    });
}
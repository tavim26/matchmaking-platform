using Matchmaking.Domain.Entities;
using Matchmaking.Infrastructure.Identity;
using Matchmaking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

public record RegisterRequest(string Username, string Email, string Password);
public record LoginRequest(string Email, string Password);

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserManager<ApplicationUser> userManager, AppDbContext db, JwtTokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Username, Email = request.Email };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        db.Players.Add(new Player { Id = user.Id, Username = request.Username, Email = request.Email });
        await db.SaveChangesAsync();

        return Ok(new { user.Id, request.Username });
    }
    
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
            return Unauthorized(new { message = "Email sau parolă greșită." });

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
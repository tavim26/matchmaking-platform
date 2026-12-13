using Matchmaking.Api.Extensions;
using Matchmaking.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Matchmaking.Api.Controllers;

public class AuthController(IIdentityService identityService) : ApiControllerBase
{
    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await identityService.RegisterAsync(request, cancellationToken);
        if (result.Succeeded)
            return Ok(result.Value);

        return ValidationProblem(new ValidationProblemDetails(
            new Dictionary<string, string[]> { ["Registration"] = result.Errors.ToArray() }));
    }

    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await identityService.LoginAsync(request);
        return result.Succeeded
            ? Ok(result.Value)
            : Fail(StatusCodes.Status401Unauthorized, result.Errors[0]);
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        id = User.GetPlayerId(),
        username = User.Identity?.Name
    });
}
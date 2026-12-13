using Microsoft.AspNetCore.Mvc;

namespace Matchmaking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    // Error responses use the same ProblemDetails format as the global exception handler
    protected ObjectResult Fail(int statusCode, string detail) =>
        Problem(detail: detail, statusCode: statusCode);
}
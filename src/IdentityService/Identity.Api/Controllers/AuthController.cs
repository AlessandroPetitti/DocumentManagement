using Identity.Application.Auth;
using Identity.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

/// <summary>User authentication and JWT issuance.</summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Verifies the credentials and returns a JWT access token (Bearer).</summary>
    [HttpPost("token")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateToken(
        LoginRequest request,
        [FromServices] LoginCommandHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new LoginCommand(request.Username, request.Password), cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        if (result.Errors.All(e => e.Type == ErrorType.Validation))
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Message);
            }

            return ValidationProblem(title: "The request is not valid.", modelStateDictionary: ModelState);
        }

        return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication failed.", detail: result.Errors[0].Message);
    }
}

public sealed record LoginRequest(string Username, string Password);

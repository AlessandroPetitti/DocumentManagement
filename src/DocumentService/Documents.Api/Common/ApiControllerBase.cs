using Documents.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Documents.Api.Common;

/// <summary>
/// Base controller: translates application outcomes (Result pattern) into HTTP responses
/// in ProblemDetails format (RFC 9457).
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Error mapping:
    /// Validation → 400, NotFound → 404, BusinessRule → 422.
    /// </summary>
    protected IActionResult Problem(Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot build an error response from a successful result.");
        }

        if (result.Errors.All(e => e.Type == ErrorType.Validation))
        {
            // Going through the ModelState, the response is built by the ProblemDetailsFactory (traceId included).
            foreach (var validationError in result.Errors)
            {
                ModelState.AddModelError(validationError.Code, validationError.Message);
            }

            return ValidationProblem(title: "The request is not valid.", modelStateDictionary: ModelState);
        }

        var error = result.Errors.First(e => e.Type != ErrorType.Validation);
        var problem = Problem(
            statusCode: StatusCode(error.Type),
            title: Title(error.Type),
            detail: error.Message);

        if (problem.Value is ProblemDetails details)
        {
            details.Extensions["code"] = error.Code;
        }

        return problem;
    }

    private static int StatusCode(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status400BadRequest
    };

    private static string Title(ErrorType type) => type switch
    {
        ErrorType.NotFound => "Resource not found.",
        ErrorType.BusinessRule => "Operation not allowed by business rules.",
        _ => "The request is not valid."
    };
}

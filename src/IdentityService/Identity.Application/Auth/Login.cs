using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Auth;

public sealed record LoginCommand(string Username, string Password);

public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn, DateTimeOffset ExpiresAt);

public static class AuthErrors
{
    /// <summary>Deliberately generic message: it does not reveal whether the user exists (user enumeration).</summary>
    public static readonly Error InvalidCredentials = Error.Unauthorized("Auth.InvalidCredentials", "Invalid credentials.");
}

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}

/// <summary>Authenticates the user with username and password and issues a JWT.</summary>
public sealed class LoginCommandHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IValidator<LoginCommand> validator,
    TimeProvider timeProvider,
    ILogger<LoginCommandHandler> logger)
{
    public async Task<Result<TokenResponse>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TokenResponse>.Failure(
                validation.Errors.Select(e => Error.Validation(e.PropertyName, e.ErrorMessage)).ToList());
        }

        var user = await users.FindByUsernameAsync(command.Username.Trim(), cancellationToken);
        if (user is null)
        {
            logger.LogWarning("Failed login attempt: unknown user");
            return AuthErrors.InvalidCredentials;
        }

        if (!passwordHasher.Verify(user.PasswordHash, command.Password))
        {
            logger.LogWarning("Failed login attempt for user {UserId}", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        var token = tokenService.CreateToken(user);
        var expiresIn = (int)Math.Max(0, (token.ExpiresAt - timeProvider.GetUtcNow()).TotalSeconds);

        logger.LogInformation("Token issued for user {UserId}", user.Id);
        return new TokenResponse(token.Token, "Bearer", expiresIn, token.ExpiresAt);
    }
}

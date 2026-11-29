using Identity.Application.Abstractions;
using Identity.Application.Auth;
using Identity.Application.Common;
using Identity.Application.Users;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Identity.Tests;

public sealed class LoginCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 10, 0, 0, TimeSpan.Zero);

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly LoginCommandHandler _handler;
    private readonly User _sales = new(Guid.NewGuid(), "sales", "hash-sales", [Roles.Sales]);

    public LoginCommandHandlerTests()
    {
        _users.FindByUsernameAsync("sales", Arg.Any<CancellationToken>()).Returns(_sales);
        _hasher.Verify("hash-sales", "correct-password").Returns(true);
        _tokens.CreateToken(_sales).Returns(new AccessToken("jwt-token", Now.AddMinutes(60)));

        _handler = new LoginCommandHandler(
            _users, _hasher, _tokens, new LoginCommandValidator(), new FakeTimeProvider(Now),
            NullLogger<LoginCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsBearerToken()
    {
        var result = await _handler.HandleAsync(new LoginCommand(" sales ", "correct-password"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt-token", result.Value.AccessToken);
        Assert.Equal("Bearer", result.Value.TokenType);
        Assert.Equal(3600, result.Value.ExpiresIn);
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsGenericUnauthorized()
    {
        var result = await _handler.HandleAsync(new LoginCommand("sales", "wrong-password"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.InvalidCredentials, Assert.Single(result.Errors));
        _tokens.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsSameGenericError()
    {
        var result = await _handler.HandleAsync(new LoginCommand("ghost", "any-password"), CancellationToken.None);

        Assert.Equal(AuthErrors.InvalidCredentials, Assert.Single(result.Errors));
        _tokens.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Theory]
    [InlineData("", "password", "Username")]
    [InlineData("sales", "", "Password")]
    public async Task Handle_MissingCredentials_ReturnsValidationError(string username, string password, string expectedField)
    {
        var result = await _handler.HandleAsync(new LoginCommand(username, password), CancellationToken.None);

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(expectedField, error.Code);
        await _users.DidNotReceiveWithAnyArgs().FindByUsernameAsync(default!, default);
    }
}

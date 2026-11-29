using System.Text;
using Identity.Application.Users;
using Identity.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Tests;

public sealed class SecurityTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "unit-tests-signing-key-0123456789abcdef",
        AccessTokenLifetimeMinutes = 30
    };

    [Fact]
    public async Task JwtTokenService_IssuesSignedTokenWithIdentityAndRoles()
    {
        var now = DateTimeOffset.UtcNow;
        var service = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options), new FakeTimeProvider(now));
        var user = new User(Guid.NewGuid(), "manager", "hash", [Roles.Manager, Roles.Sales]);

        var token = service.CreateToken(user);

        Assert.Equal(now.AddMinutes(30), token.ExpiresAt);

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Options.SigningKey))
        });

        Assert.True(validation.IsValid);
        var jwt = (JsonWebToken)validation.SecurityToken;
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("manager", jwt.GetClaim("name").Value);
        Assert.Equal([Roles.Manager, Roles.Sales], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
    }

    [Fact]
    public async Task JwtTokenService_TokenSignedWithAnotherKey_IsRejected()
    {
        var service = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options), TimeProvider.System);
        var token = service.CreateToken(new User(Guid.NewGuid(), "sales", "hash", [Roles.Sales]));

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("another-signing-key-0123456789abcdefgh"))
        });

        Assert.False(validation.IsValid);
    }

    [Fact]
    public void PasswordHasher_HashesWithSaltAndVerifies()
    {
        var hasher = new AspNetPasswordHasher();

        var first = hasher.Hash("Sales#2026");
        var second = hasher.Hash("Sales#2026");

        Assert.NotEqual("Sales#2026", first);
        Assert.NotEqual(first, second);
        Assert.True(hasher.Verify(first, "Sales#2026"));
        Assert.False(hasher.Verify(first, "sales#2026"));
    }
}

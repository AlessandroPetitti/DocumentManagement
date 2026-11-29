using Identity.Application.Users;
using Identity.Infrastructure.Security;
using Identity.Infrastructure.Users;
using Microsoft.Extensions.Options;

namespace Identity.Tests;

public sealed class ConfigurationUserRepositoryTests
{
    private readonly AspNetPasswordHasher _hasher = new();
    private readonly ConfigurationUserRepository _repository;

    public ConfigurationUserRepositoryTests()
    {
        var users = new List<UserOptions>
        {
            new() { Username = "sales", Password = "Sales#2026", Roles = [Roles.Sales, "NotARole"] }
        };
        _repository = new ConfigurationUserRepository(Options.Create(users), _hasher);
    }

    [Fact]
    public async Task FindByUsername_IsCaseInsensitiveAndStoresOnlyTheHash()
    {
        var user = await _repository.FindByUsernameAsync("SALES", CancellationToken.None);

        Assert.NotNull(user);
        Assert.NotEqual("Sales#2026", user.PasswordHash);
        Assert.True(_hasher.Verify(user.PasswordHash, "Sales#2026"));
        Assert.Equal([Roles.Sales], user.Roles);
    }

    [Fact]
    public async Task FindByUsername_UnknownUser_ReturnsNull()
    {
        var user = await _repository.FindByUsernameAsync("ghost", CancellationToken.None);

        Assert.Null(user);
    }
}

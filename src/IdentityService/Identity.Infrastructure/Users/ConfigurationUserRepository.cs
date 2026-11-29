using System.Security.Cryptography;
using System.Text;
using Identity.Application.Abstractions;
using Identity.Application.Users;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Users;

/// <summary>User defined in the <c>Users</c> configuration section.</summary>
public sealed class UserOptions
{
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public List<string> Roles { get; init; } = [];
}

/// <summary>
/// User store read from configuration: enough to demonstrate authentication at a conceptual level.
/// Passwords are hashed when the store is built and never kept in clear text in memory.
/// </summary>
/// <remarks>
/// Extension point – dedicated user store (analysis §1.2), not implemented in this conceptual version:
/// a MongoUserRepository in this same layer would implement <see cref="IUserRepository"/> on a "users" collection
/// of the Identity Service's own database (normalized username with a unique index, password hash, roles, active flag).
/// Only the DI registration would change: the Application layer and the login use case stay untouched.
/// User and role management would then be exposed through dedicated endpoints protected by an administrator role.
/// </remarks>
internal sealed class ConfigurationUserRepository : IUserRepository
{
    private readonly Dictionary<string, User> _users;

    public ConfigurationUserRepository(IOptions<List<UserOptions>> options, IPasswordHasher passwordHasher)
    {
        _users = options.Value
            .Where(u => !string.IsNullOrWhiteSpace(u.Username) && !string.IsNullOrEmpty(u.Password))
            .ToDictionary(
                u => u.Username.Trim(),
                u => new User(
                    StableId(u.Username),
                    u.Username.Trim(),
                    passwordHasher.Hash(u.Password),
                    u.Roles.Where(Roles.All.Contains).ToList()),
                StringComparer.OrdinalIgnoreCase);
    }

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
        Task.FromResult(_users.GetValueOrDefault(username.Trim()));

    /// <summary>Deterministic id derived from the username, so the token subject is stable across restarts.</summary>
    private static Guid StableId(string username) =>
        new(MD5.HashData(Encoding.UTF8.GetBytes(username.Trim().ToUpperInvariant())));
}

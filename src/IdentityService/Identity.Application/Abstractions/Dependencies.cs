using Identity.Application.Users;

namespace Identity.Application.Abstractions;

public interface IUserRepository
{
    /// <summary>Case-insensitive lookup by username.</summary>
    Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}

/// <summary>Access token issued to an authenticated user.</summary>
public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateToken(User user);
}

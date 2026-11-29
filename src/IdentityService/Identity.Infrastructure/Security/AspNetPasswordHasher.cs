using Identity.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Security;

/// <summary>
/// Adapter over the ASP.NET Core Identity password hasher (PBKDF2 with salt and configurable iterations),
/// without adopting the whole Identity stack.
/// </summary>
internal sealed class AspNetPasswordHasher : IPasswordHasher
{
    private static readonly object HashOwner = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(HashOwner, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(HashOwner, passwordHash, password) is
            PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Documents.Application.Abstractions;

namespace Documents.Api.Security;

/// <summary>
/// Validation parameters for the JWT tokens issued by the Identity Service.
/// The signing key is a secret: in production it comes from an environment variable / Kubernetes Secret.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>HMAC-SHA256 symmetric key (at least 256 bits).</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;
}

/// <summary>Roles defined by the Identity Service.</summary>
public static class Roles
{
    public const string Viewer = "Viewer";
    public const string Sales = "Sales";
    public const string Manager = "Manager";
}

/// <summary>Document Service authorization policies, based on the roles carried by the token.</summary>
public static class Policies
{
    /// <summary>Reading documents.</summary>
    public const string DocumentsRead = "documents:read";

    /// <summary>Creating, editing, generating and sending documents.</summary>
    public const string DocumentsWrite = "documents:write";

    /// <summary>Approving and rejecting documents.</summary>
    public const string DocumentsApprove = "documents:approve";
}

/// <summary>Standard JWT claims used (without mapping to .NET claim types).</summary>
public static class JwtClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Role = "role";
}

/// <summary>Current user, taken from the token claims.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string UserId =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(JwtClaims.Subject)
        ?? throw new InvalidOperationException("The user is not authenticated.");
}

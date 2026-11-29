namespace Identity.Application.Users;

/// <summary>Application user with credentials (hash) and assigned roles.</summary>
public sealed record User(Guid Id, string Username, string PasswordHash, IReadOnlyCollection<string> Roles);

/// <summary>
/// Roles managed by the Identity Service. Their application meaning (what each role can do)
/// is defined by each service through its own authorization policies.
/// </summary>
public static class Roles
{
    public const string Viewer = "Viewer";
    public const string Sales = "Sales";
    public const string Manager = "Manager";

    public static readonly IReadOnlySet<string> All = new HashSet<string>([Viewer, Sales, Manager], StringComparer.Ordinal);
}

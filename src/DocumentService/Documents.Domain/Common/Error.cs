namespace Documents.Domain.Common;

/// <summary>
/// Error category: lets outer layers (e.g. the API) translate an outcome into a consistent
/// response without knowing every single error code.
/// </summary>
public enum ErrorType
{
    Validation,
    NotFound,
    BusinessRule
}

/// <summary>Expected application or domain error (Result pattern).</summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);
}

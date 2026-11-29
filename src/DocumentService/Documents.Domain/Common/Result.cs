namespace Documents.Domain.Common;

/// <summary>
/// Explicit outcome of an operation. Expected business errors are returned as values
/// instead of being thrown as exceptions.
/// </summary>
public class Result
{
    private static readonly Result SuccessResult = new([]);

    protected Result(IReadOnlyList<Error> errors) => Errors = errors;

    public IReadOnlyList<Error> Errors { get; }
    public bool IsSuccess => Errors.Count == 0;
    public bool IsFailure => !IsSuccess;

    /// <summary>First error: convenient when the outcome contains a single error.</summary>
    public Error Error => IsFailure
        ? Errors[0]
        : throw new InvalidOperationException("A successful result has no errors.");

    public static Result Success() => SuccessResult;
    public static Result<T> Success<T>(T value) => new(value, []);
    public static Result Failure(Error error) => new([error]);
    public static Result Failure(IEnumerable<Error> errors) => new(EnsureNotEmpty(errors));
    public static Result<T> Failure<T>(Error error) => new(default, [error]);
    public static Result<T> Failure<T>(IEnumerable<Error> errors) => new(default, EnsureNotEmpty(errors));

    /// <summary>Combines several outcomes: successful only if all of them are, otherwise collects every error.</summary>
    public static Result Combine(params Result[] results)
    {
        var errors = results.SelectMany(r => r.Errors).ToArray();
        return errors.Length == 0 ? Success() : new Result(errors);
    }

    public static implicit operator Result(Error error) => Failure(error);

    private static Error[] EnsureNotEmpty(IEnumerable<Error> errors)
    {
        var array = errors.ToArray();
        return array.Length > 0
            ? array
            : throw new ArgumentException("A failed result must contain at least one error.", nameof(errors));
    }
}

/// <summary>Outcome of an operation that produces a value when successful.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, IReadOnlyList<Error> errors) : base(errors) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({Error.Code}).");

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure<T>(error);
}

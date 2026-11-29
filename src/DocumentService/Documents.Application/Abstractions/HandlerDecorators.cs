using Documents.Domain.Common;
using FluentValidation;

namespace Documents.Application.Abstractions;

/// <summary>Runs the FluentValidation validators registered for the command before the handler.</summary>
internal sealed class ValidatingCommandHandler<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var errors = await RequestValidation.ValidateAsync(command, validators, cancellationToken);
        return errors.Count > 0
            ? Result.Failure<TResult>(errors)
            : await inner.HandleAsync(command, cancellationToken);
    }
}

/// <summary>Runs the FluentValidation validators registered for the query before the handler.</summary>
internal sealed class ValidatingQueryHandler<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        var errors = await RequestValidation.ValidateAsync(query, validators, cancellationToken);
        return errors.Count > 0
            ? Result.Failure<TResult>(errors)
            : await inner.HandleAsync(query, cancellationToken);
    }
}

internal static class RequestValidation
{
    public static async Task<IReadOnlyList<Error>> ValidateAsync<T>(
        T request, IEnumerable<IValidator<T>> validators, CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            errors.AddRange(validation.Errors.Select(f => Error.Validation(f.PropertyName, f.ErrorMessage)));
        }

        return errors;
    }
}

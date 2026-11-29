using Documents.Domain.Common;

namespace Documents.Application.Abstractions;

/// <summary>Write operation (CQRS): changes the system state.</summary>
public interface ICommand<TResult>;

/// <summary>Read operation (CQRS): does not change the system state.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}

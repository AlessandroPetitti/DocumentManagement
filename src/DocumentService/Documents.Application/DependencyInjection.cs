using Documents.Application.Abstractions;
using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Documents.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // Commands (write side)
        services.AddCommandHandler<CreateDocumentCommand, DocumentDto, CreateDocumentCommandHandler>();
        services.AddCommandHandler<UpdateDocumentCommand, DocumentDto, UpdateDocumentCommandHandler>();
        services.AddCommandHandler<GenerateDocumentCommand, DocumentDto, GenerateDocumentCommandHandler>();
        services.AddCommandHandler<ChangeDocumentStatusCommand, DocumentDto, ChangeDocumentStatusCommandHandler>();

        // Queries (read side)
        services.AddQueryHandler<GetDocumentByIdQuery, DocumentDto, GetDocumentByIdQueryHandler>();
        services.AddQueryHandler<SearchDocumentsQuery, PagedResult<DocumentSummaryDto>, SearchDocumentsQueryHandler>();

        return services;
    }

    /// <summary>Registers the handler decorated with input validation.</summary>
    private static void AddCommandHandler<TCommand, TResult, THandler>(this IServiceCollection services)
        where TCommand : ICommand<TResult>
        where THandler : class, ICommandHandler<TCommand, TResult>
    {
        services.AddScoped<THandler>();
        services.AddScoped<ICommandHandler<TCommand, TResult>>(sp =>
            new ValidatingCommandHandler<TCommand, TResult>(
                sp.GetRequiredService<THandler>(),
                sp.GetServices<IValidator<TCommand>>()));
    }

    private static void AddQueryHandler<TQuery, TResult, THandler>(this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult>
    {
        services.AddScoped<THandler>();
        services.AddScoped<IQueryHandler<TQuery, TResult>>(sp =>
            new ValidatingQueryHandler<TQuery, TResult>(
                sp.GetRequiredService<THandler>(),
                sp.GetServices<IValidator<TQuery>>()));
    }
}

using Documents.Application.Abstractions;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Common;
using Documents.Domain.Documents;

namespace Documents.Application.Documents.Queries;

public sealed record GetDocumentByIdQuery(Guid DocumentId) : IQuery<DocumentDto>;

/// <summary>Paged document search; the provided criteria are combined with AND.</summary>
public sealed record SearchDocumentsQuery(
    DocumentType? Type = null,
    DocumentStatus? Status = null,
    string? CustomerName = null,
    Guid? SourceDocumentId = null,
    int Page = 1,
    int PageSize = SearchDocumentsQuery.DefaultPageSize) : IQuery<PagedResult<DocumentSummaryDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

internal sealed class GetDocumentByIdQueryHandler(IDocumentReadDataSource dataSource)
    : IQueryHandler<GetDocumentByIdQuery, DocumentDto>
{
    public async Task<Result<DocumentDto>> HandleAsync(GetDocumentByIdQuery query, CancellationToken cancellationToken)
    {
        var document = await dataSource.GetByIdAsync(query.DocumentId, cancellationToken);
        return document is null ? ApplicationErrors.DocumentNotFound(query.DocumentId) : document;
    }
}

internal sealed class SearchDocumentsQueryHandler(IDocumentReadDataSource dataSource)
    : IQueryHandler<SearchDocumentsQuery, PagedResult<DocumentSummaryDto>>
{
    public async Task<Result<PagedResult<DocumentSummaryDto>>> HandleAsync(
        SearchDocumentsQuery query, CancellationToken cancellationToken) =>
        await dataSource.SearchAsync(query, cancellationToken);
}

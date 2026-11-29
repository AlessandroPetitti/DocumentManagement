using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using Documents.Domain.Documents;

namespace Documents.Application.Abstractions;

/// <summary>Authenticated user performing the operation.</summary>
public interface ICurrentUser
{
    string UserId { get; }
}

/// <summary>
/// Repository of the <see cref="Document"/> aggregate (write side).
/// The implementation lives in the Infrastructure layer.
/// </summary>
public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Document document, CancellationToken cancellationToken);

    Task UpdateAsync(Document document, CancellationToken cancellationToken);
}

/// <summary>
/// Read-only data source (CQRS query side): returns read models directly
/// without rebuilding the domain aggregate.
/// </summary>
public interface IDocumentReadDataSource
{
    Task<DocumentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<DocumentSummaryDto>> SearchAsync(SearchDocumentsQuery query, CancellationToken cancellationToken);
}

/// <summary>Generates progressive document numbers (e.g. QT-2026-000001).</summary>
public interface IDocumentNumberGenerator
{
    Task<string> NextAsync(DocumentType type, int year, CancellationToken cancellationToken);
}

using System.Collections.Concurrent;
using Documents.Application.Abstractions;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Mapping;
using Documents.Application.Documents.Queries;
using Documents.Domain.Documents;

namespace Documents.IntegrationTests.Infrastructure;

/// <summary>
/// In-memory data store replacing MongoDB in the API tests: it allows verifying the full
/// HTTP pipeline without external dependencies. It stores copies (snapshots) of the aggregates,
/// as a real data store would.
/// </summary>
internal sealed class InMemoryDocumentStore : IDocumentRepository, IDocumentReadDataSource, IDocumentNumberGenerator
{
    private readonly ConcurrentDictionary<Guid, Document> _documents = new();
    private readonly ConcurrentDictionary<string, long> _counters = new();

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_documents.TryGetValue(id, out var document) ? Snapshot(document) : null);

    public Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        if (!_documents.TryAdd(document.Id, Snapshot(document)))
        {
            throw new InvalidOperationException("Document already exists.");
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(Document document, CancellationToken cancellationToken)
    {
        _documents[document.Id] = Snapshot(document);
        return Task.CompletedTask;
    }

    Task<DocumentDto?> IDocumentReadDataSource.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_documents.TryGetValue(id, out var document) ? DocumentMapper.ToDto(document) : null);

    public Task<PagedResult<DocumentSummaryDto>> SearchAsync(SearchDocumentsQuery query, CancellationToken cancellationToken)
    {
        var matches = _documents.Values
            .Where(d => query.Type is null || d.Type == query.Type)
            .Where(d => query.Status is null || d.Status == query.Status)
            .Where(d => query.SourceDocumentId is null || d.SourceDocumentId == query.SourceDocumentId)
            .Where(d => query.CustomerName is null || d.Customer.Name.Contains(query.CustomerName, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(d => d.UpdatedAt).ThenByDescending(d => d.Id)
            .ToList();

        var page = matches.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(ToSummaryDto).ToList();
        return Task.FromResult(new PagedResult<DocumentSummaryDto>(page, query.Page, query.PageSize, matches.Count));
    }

    public Task<string> NextAsync(DocumentType type, int year, CancellationToken cancellationToken)
    {
        var sequence = _counters.AddOrUpdate($"{type}-{year}", 1, (_, current) => current + 1);
        var prefix = type switch { DocumentType.Quote => "QT", DocumentType.Proforma => "PF", _ => "SO" };
        return Task.FromResult($"{prefix}-{year}-{sequence:D6}");
    }

    private static DocumentSummaryDto ToSummaryDto(Document document) => new(
        document.Id, document.Number, document.Type, document.Status,
        document.Customer.CustomerId, document.Customer.Name, document.Currency, document.Totals.Gross,
        document.SourceDocumentId, document.CreatedAt, document.UpdatedAt);

    /// <summary>Independent copy of the aggregate, rebuilt as the repository would from the data store.</summary>
    private static Document Snapshot(Document document)
    {
        var state = new DocumentState(
            document.Id, document.Number, document.Status, document.Customer, document.Currency, document.Items.ToList(),
            document.SourceDocumentId, document.CreatedAt, document.CreatedBy, document.UpdatedAt, document.UpdatedBy);

        return document.Terms switch
        {
            QuoteTerms terms => Quote.Restore(state, terms),
            ProformaTerms terms => Proforma.Restore(state, terms),
            SalesOrderTerms terms => SalesOrder.Restore(state, terms),
            _ => throw new InvalidOperationException("Unsupported document type.")
        };
    }
}

using System.Text.RegularExpressions;
using Documents.Application.Abstractions;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Documents.Infrastructure.Persistence;

/// <summary>
/// Read side (CQRS): queries MongoDB and returns the read models directly,
/// projecting only the fields needed for lists.
/// </summary>
internal sealed class MongoDocumentReadDataSource(MongoDbContext context) : IDocumentReadDataSource
{
    private static readonly FilterDefinitionBuilder<DocumentRecord> Filter = Builders<DocumentRecord>.Filter;

    private static readonly ProjectionDefinition<DocumentRecord> SummaryProjection = Builders<DocumentRecord>.Projection
        .Include(r => r.Id)
        .Include(r => r.Number)
        .Include(r => r.Type)
        .Include(r => r.Status)
        .Include(r => r.Customer.CustomerId)
        .Include(r => r.Customer.Name)
        .Include(r => r.Currency)
        .Include(r => r.TotalGross)
        .Include(r => r.SourceDocumentId)
        .Include(r => r.CreatedAt)
        .Include(r => r.UpdatedAt);

    /// <summary>Stable sort order for paging (index <c>updatedAt, _id</c>).</summary>
    private static readonly SortDefinition<DocumentRecord> DefaultSort = Builders<DocumentRecord>.Sort
        .Descending(r => r.UpdatedAt)
        .Descending(r => r.Id);

    public async Task<DocumentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await context.Documents.Find(Filter.Eq(r => r.Id, id)).FirstOrDefaultAsync(cancellationToken);
        return record is null ? null : DocumentRecordMapper.ToDto(record);
    }

    public async Task<PagedResult<DocumentSummaryDto>> SearchAsync(SearchDocumentsQuery query, CancellationToken cancellationToken)
    {
        var filter = BuildFilter(query);

        var totalCount = await context.Documents.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var records = await context.Documents
            .Find(filter)
            .Project<DocumentRecord>(SummaryProjection)
            .Sort(DefaultSort)
            .Skip((query.Page - 1) * query.PageSize)
            .Limit(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DocumentSummaryDto>(
            records.Select(DocumentRecordMapper.ToSummaryDto).ToList(), query.Page, query.PageSize, totalCount);
    }

    private static FilterDefinition<DocumentRecord> BuildFilter(SearchDocumentsQuery query)
    {
        var filters = new List<FilterDefinition<DocumentRecord>>();

        if (query.Type is { } type) filters.Add(Filter.Eq(r => r.Type, type));
        if (query.Status is { } status) filters.Add(Filter.Eq(r => r.Status, status));
        if (query.SourceDocumentId is { } sourceId) filters.Add(Filter.Eq(r => r.SourceDocumentId, sourceId));

        // Case-insensitive "contains" search (input is always escaped to prevent regex injection).
        if (!string.IsNullOrWhiteSpace(query.CustomerName))
        {
            var pattern = Regex.Escape(query.CustomerName.Trim());
            filters.Add(Filter.Regex(r => r.Customer.Name, new BsonRegularExpression(pattern, "i")));
        }

        return filters.Count == 0 ? Filter.Empty : Filter.And(filters);
    }
}

using Documents.Application.Abstractions;
using Documents.Domain.Documents;
using MongoDB.Driver;

namespace Documents.Infrastructure.Persistence;

internal sealed class MongoDocumentRepository(MongoDbContext context) : IDocumentRepository
{
    private static readonly FilterDefinitionBuilder<DocumentRecord> Filter = Builders<DocumentRecord>.Filter;

    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await context.Documents
            .Find(Filter.Eq(r => r.Id, id))
            .FirstOrDefaultAsync(cancellationToken);

        return record is null ? null : DocumentRecordMapper.ToDomain(record);
    }

    public Task AddAsync(Document document, CancellationToken cancellationToken) =>
        context.Documents.InsertOneAsync(DocumentRecordMapper.ToRecord(document), cancellationToken: cancellationToken);

    // Extension point – optimistic concurrency (analysis §3.6), not implemented in this conceptual version:
    // - Document gets a Version property, incremented once per load/save cycle, and the client sends
    //   the version it read in the PUT body (or as an If-Match header).
    // - The replace is filtered on both keys: Filter.Eq(r => r.Id, id) & Filter.Eq(r => r.Version, versionRead),
    //   and the new record is written with Version + 1.
    // - If MatchedCount == 0 another user changed the document in the meantime: the repository returns false,
    //   the handler returns a Conflict error and the API answers 409, so the client reloads before retrying.
    public Task UpdateAsync(Document document, CancellationToken cancellationToken) =>
        context.Documents.ReplaceOneAsync(
            Filter.Eq(r => r.Id, document.Id), DocumentRecordMapper.ToRecord(document), cancellationToken: cancellationToken);
}

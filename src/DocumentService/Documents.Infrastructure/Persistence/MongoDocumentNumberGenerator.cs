using Documents.Application.Abstractions;
using Documents.Domain.Documents;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Documents.Infrastructure.Persistence;

/// <summary>
/// Progressive numbering per document type and year, using an atomic counter ($inc with upsert)
/// in the <c>counters</c> collection. Format: <c>QT-2026-000001</c>.
/// </summary>
internal sealed class MongoDocumentNumberGenerator(MongoDbContext context) : IDocumentNumberGenerator
{
    public async Task<string> NextAsync(DocumentType type, int year, CancellationToken cancellationToken)
    {
        var counterId = $"{type}-{year}";

        var counter = await context.Counters.FindOneAndUpdateAsync(
            Builders<BsonDocument>.Filter.Eq("_id", counterId),
            Builders<BsonDocument>.Update.Inc("sequence", 1L),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After },
            cancellationToken);

        return DocumentNumberFormat.Format(type, year, counter["sequence"].ToInt64());
    }
}

public static class DocumentNumberFormat
{
    public static string Format(DocumentType type, int year, long sequence) => $"{Prefix(type)}-{year}-{sequence:D6}";

    private static string Prefix(DocumentType type) => type switch
    {
        DocumentType.Quote => "QT",
        DocumentType.Proforma => "PF",
        DocumentType.SalesOrder => "SO",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported document type.")
    };
}

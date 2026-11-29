using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Documents.Infrastructure.Persistence;

/// <summary>
/// Creates at startup the indexes required by the queries exposed by the API.
/// Index creation is idempotent; a failure is logged without blocking startup
/// (MongoDB availability is reported by the readiness probe).
/// </summary>
internal sealed class MongoIndexesInitializer(
    MongoDbContext context,
    IOptions<MongoDbOptions> options,
    ILogger<MongoIndexesInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.CreateIndexesOnStartup)
        {
            return;
        }

        var keys = Builders<DocumentRecord>.IndexKeys;
        var indexes = new[]
        {
            // Guarantees unique numbering.
            new CreateIndexModel<DocumentRecord>(keys.Ascending(r => r.Number),
                new CreateIndexOptions { Name = "ux_number", Unique = true }),

            // Search by type and status, sorted by time.
            new CreateIndexModel<DocumentRecord>(
                keys.Ascending(r => r.Type).Ascending(r => r.Status).Descending(r => r.UpdatedAt),
                new CreateIndexOptions { Name = "ix_type_status_updatedAt" }),

            // Documents derived from a parent document.
            new CreateIndexModel<DocumentRecord>(keys.Ascending(r => r.SourceDocumentId),
                new CreateIndexOptions { Name = "ix_sourceDocumentId" }),

            // Sorting and paging.
            new CreateIndexModel<DocumentRecord>(
                keys.Descending(r => r.UpdatedAt).Descending(r => r.Id),
                new CreateIndexOptions { Name = "ix_updatedAt_id" })
        };

        try
        {
            await context.Documents.Indexes.CreateManyAsync(indexes, cancellationToken);
            logger.LogInformation("MongoDB indexes verified on collection {Collection}", MongoDbContext.DocumentsCollection);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            logger.LogError(ex, "Unable to create the MongoDB indexes");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

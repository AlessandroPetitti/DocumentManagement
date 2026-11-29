using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Documents.Infrastructure.Persistence;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string DatabaseName { get; init; } = "documents";

    /// <summary>Creates the indexes at startup (idempotent operation).</summary>
    public bool CreateIndexesOnStartup { get; init; } = true;
}

/// <summary>Access to the Document Service collections.</summary>
internal sealed class MongoDbContext
{
    public const string DocumentsCollection = "documents";
    public const string CountersCollection = "counters";

    public MongoDbContext(IMongoClient client, string databaseName)
    {
        MongoConventions.Register();
        Database = client.GetDatabase(databaseName);
        Documents = Database.GetCollection<DocumentRecord>(DocumentsCollection);
        Counters = Database.GetCollection<BsonDocument>(CountersCollection);
    }

    public IMongoDatabase Database { get; }
    public IMongoCollection<DocumentRecord> Documents { get; }
    public IMongoCollection<BsonDocument> Counters { get; }
}

/// <summary>BSON serialization conventions, registered once per process.</summary>
internal static class MongoConventions
{
    private static readonly Lazy<bool> Registration = new(() =>
    {
        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new EnumRepresentationConvention(BsonType.String),
            new IgnoreExtraElementsConvention(true),
            new IgnoreIfNullConvention(true)
        };
        ConventionRegistry.Register(
            "DocumentsConventions", pack, t => t.Namespace?.StartsWith("Documents.", StringComparison.Ordinal) == true);

        // Guids in standard format (UUID binary subtype 4) and amounts as Decimal128 (no precision loss).
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        BsonSerializer.TryRegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
        return true;
    });

    public static void Register() => _ = Registration.Value;
}

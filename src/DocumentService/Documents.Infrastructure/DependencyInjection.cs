using Documents.Application.Abstractions;
using Documents.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Documents.Infrastructure;

public static class DependencyInjection
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MongoDbOptions>()
            .Bind(configuration.GetSection(MongoDbOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // MongoClient is thread-safe and manages the connection pool: it must be registered as a singleton.
        services.AddSingleton<IMongoClient>(sp =>
            new MongoClient(sp.GetRequiredService<IOptions<MongoDbOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => new MongoDbContext(
            sp.GetRequiredService<IMongoClient>(),
            sp.GetRequiredService<IOptions<MongoDbOptions>>().Value.DatabaseName));

        services.AddScoped<IDocumentRepository, MongoDocumentRepository>();
        services.AddScoped<IDocumentReadDataSource, MongoDocumentReadDataSource>();
        services.AddScoped<IDocumentNumberGenerator, MongoDocumentNumberGenerator>();
        services.AddHostedService<MongoIndexesInitializer>();

        services.AddHealthChecks().AddCheck<MongoDbHealthCheck>("mongodb", tags: [ReadyTag]);

        return services;
    }
}

internal sealed class MongoDbHealthCheck(MongoDbContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext healthContext, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MongoDB is unreachable.", ex);
        }
    }
}

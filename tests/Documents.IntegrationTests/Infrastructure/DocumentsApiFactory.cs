using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Documents.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Documents.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the Document Service in memory with the real pipeline (authentication, authorization,
/// validation, error handling), replacing only the MongoDB persistence.
/// </summary>
public sealed class DocumentsApiFactory : WebApplicationFactory<Program>
{
    private const string Issuer = "integration-tests-issuer";
    private const string Audience = "integration-tests-audience";
    private const string SigningKey = "integration-tests-signing-key-0123456789abcdef";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["MongoDb:ConnectionString"] = "mongodb://localhost:27017",
            ["MongoDb:CreateIndexesOnStartup"] = "false",
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:SigningKey"] = SigningKey
        }));

        builder.ConfigureTestServices(services =>
        {
            var store = new InMemoryDocumentStore();
            services.RemoveAll<IDocumentRepository>();
            services.RemoveAll<IDocumentReadDataSource>();
            services.RemoveAll<IDocumentNumberGenerator>();
            services.AddSingleton<IDocumentRepository>(store);
            services.AddSingleton<IDocumentReadDataSource>(store);
            services.AddSingleton<IDocumentNumberGenerator>(store);
        });
    }

    /// <summary>Authenticated client with a token signed like those issued by the Identity Service.</summary>
    public HttpClient CreateClientWithRoles(params string[] roles)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(roles));
        return client;
    }

    private static string CreateToken(string[] roles)
    {
        var claims = new List<Claim>
        {
            new("sub", $"user-{string.Join('-', roles).ToLowerInvariant()}"),
            new("name", "integration-test-user")
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)), SecurityAlgorithms.HmacSha256)
        });
    }
}

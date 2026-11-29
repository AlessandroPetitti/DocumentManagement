using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Documents;
using Documents.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Documents.IntegrationTests;

public sealed class DocumentsApiTests(DocumentsApiFactory factory) : IClassFixture<DocumentsApiFactory>
{
    private const string BaseUrl = "/api/v1/documents";
    private static readonly JsonSerializerOptions Json = DocumentsApiFactory.Json;
    private static readonly DateOnly InOneMonth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));

    private readonly HttpClient _sales = factory.CreateClientWithRoles("Sales");
    private readonly HttpClient _manager = factory.CreateClientWithRoles("Manager");
    private readonly HttpClient _viewer = factory.CreateClientWithRoles("Viewer");

    private static object QuoteRequest(string currency = "EUR", decimal quantity = 2) => new
    {
        type = "Quote",
        customer = new
        {
            customerId = "CUST-001",
            name = "Acme Ltd",
            vatNumber = "IT01234567890",
            email = "billing@acme.example",
            address = "1 Main Street, Milan"
        },
        currency,
        items = new[]
        {
            new { productCode = "SRV-HOST", description = "Managed hosting", quantity, unitPrice = 100m, discountPercent = 0m, vatRate = 22m }
        },
        terms = new { validUntil = InOneMonth }
    };

    [Fact]
    public async Task Request_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync(BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsViewer_Returns403()
    {
        var response = await _viewer.PostAsJsonAsync(BaseUrl, QuoteRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CommercialFlow_QuoteToProforma_WorksEndToEnd()
    {
        // 1. Create the quote
        var createResponse = await _sales.PostAsJsonAsync(BaseUrl, QuoteRequest());
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var quote = (await createResponse.Content.ReadFromJsonAsync<DocumentDto>(Json))!;
        Assert.Equal(DocumentStatus.Complete, quote.Status);
        Assert.Equal(244m, quote.TotalGross);
        Assert.EndsWith($"{BaseUrl}/{quote.Id}", createResponse.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        // 2. Send (Sales) and approve (Manager only)
        Assert.Equal(HttpStatusCode.OK, (await _sales.PostAsync($"{BaseUrl}/{quote.Id}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _sales.PostAsync($"{BaseUrl}/{quote.Id}/approve", null)).StatusCode);
        var approveResponse = await _manager.PostAsync($"{BaseUrl}/{quote.Id}/approve", null);
        Assert.Equal(DocumentStatus.Approved, (await approveResponse.Content.ReadFromJsonAsync<DocumentDto>(Json))!.Status);

        // 3. Generate the proforma
        var generateResponse = await _sales.PostAsJsonAsync($"{BaseUrl}/{quote.Id}/derived-documents", new
        {
            targetType = "Proforma",
            terms = new { paymentTerms = "Bank transfer, 30 days from invoice date", paymentDueDate = InOneMonth }
        });
        Assert.Equal(HttpStatusCode.Created, generateResponse.StatusCode);
        var proforma = (await generateResponse.Content.ReadFromJsonAsync<DocumentDto>(Json))!;
        Assert.Equal(DocumentType.Proforma, proforma.Type);
        Assert.Equal(quote.Id, proforma.SourceDocumentId);
        Assert.Equal(quote.TotalGross, proforma.TotalGross);
        Assert.StartsWith("PF-", proforma.Number);

        // 4. Search the documents derived from the quote (also allowed to the Viewer role)
        var search = await _viewer.GetFromJsonAsync<PagedResult<DocumentSummaryDto>>(
            $"{BaseUrl}?type=Proforma&sourceDocumentId={quote.Id}", Json);
        Assert.Equal(1, search!.TotalCount);
        Assert.Equal(proforma.Id, search.Items[0].Id);
    }

    [Fact]
    public async Task Create_InvalidInput_Returns400WithFieldErrors()
    {
        var response = await _sales.PostAsJsonAsync(BaseUrl, QuoteRequest(currency: "EURO", quantity: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Contains("Currency", problem!.Errors.Keys);
        Assert.Contains("Items[0].Quantity", problem.Errors.Keys);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task Create_UnknownDocumentType_Returns400()
    {
        var response = await _sales.PostAsJsonAsync(BaseUrl, new { type = "Invoice", customer = new { name = "Acme" }, currency = "EUR", items = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Generate_FromQuoteNotApproved_Returns422WithErrorCode()
    {
        var quote = await CreateQuoteAsync();

        var response = await _sales.PostAsJsonAsync($"{BaseUrl}/{quote.Id}/derived-documents", new { targetType = "Proforma" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
        Assert.Equal("Document.SourceNotApproved", problem!.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Update_ValidContent_Returns200WithRecalculatedTotals()
    {
        var quote = await CreateQuoteAsync();
        var update = new
        {
            customer = new { name = "Acme Inc.", vatNumber = "IT01234567890", address = "1 Main Street, Milan" },
            currency = "EUR",
            items = new[] { new { description = "Managed hosting", quantity = 3m, unitPrice = 100m, discountPercent = 0m, vatRate = 22m } },
            terms = new { validUntil = InOneMonth }
        };

        var response = await _sales.PutAsJsonAsync($"{BaseUrl}/{quote.Id}", update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<DocumentDto>(Json))!;
        Assert.Equal("Acme Inc.", updated.Customer.Name);
        Assert.Equal(366m, updated.TotalGross);
    }

    [Fact]
    public async Task GetById_UnknownDocument_Returns404ProblemDetails()
    {
        var response = await _viewer.GetAsync($"{BaseUrl}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Search_InvalidPageSize_Returns400()
    {
        var response = await _viewer.GetAsync($"{BaseUrl}?pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_IsPublished()
    {
        var json = await factory.CreateClient().GetStringAsync("/openapi/v1.json");

        Assert.Contains("/api/v1/documents", json);
        Assert.Contains("\"bearer\"", json);
    }

    [Fact]
    public async Task LivenessProbe_IsAnonymous()
    {
        var response = await factory.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<DocumentDto> CreateQuoteAsync()
    {
        var response = await _sales.PostAsJsonAsync(BaseUrl, QuoteRequest());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DocumentDto>(Json))!;
    }
}

using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Documents;

namespace Documents.Application.Tests;

internal static class TestData
{
    public const string UserId = "user-sales";

    public static readonly DateTimeOffset Now = new(2026, 11, 27, 10, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    public static CustomerDto Customer() =>
        new("CUST-001", "Acme Ltd", "IT01234567890", "billing@acme.example", "1 Main Street, Milan");

    public static DocumentItemInput Item(decimal quantity = 2, decimal unitPrice = 100m, decimal vatRate = 22m) =>
        new("SRV-HOST", "Managed hosting", quantity, unitPrice, DiscountPercent: 0, vatRate);

    public static CreateDocumentCommand CreateQuoteCommand(DocumentTermsDto? terms = null) => new(
        DocumentType.Quote,
        Customer(),
        "eur",
        [Item()],
        terms ?? new DocumentTermsDto(ValidUntil: Today.AddDays(30)));

    public static Quote Quote(DocumentStatus status)
    {
        var state = new DocumentState(
            Guid.NewGuid(), "QT-2026-000001", status,
            CustomerInfo.Create("CUST-001", "Acme Ltd", "IT01234567890", null, "1 Main Street").Value,
            "EUR",
            [DocumentItem.Create("SRV-HOST", "Managed hosting", 2, 100m, 0, 22m).Value],
            null, Now.AddDays(-2), "creator", Now.AddDays(-2), "creator");

        return Domain.Documents.Quote.Restore(state, new QuoteTerms(Today.AddDays(30)));
    }
}

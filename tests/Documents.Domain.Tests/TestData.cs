using Documents.Domain.Documents;

namespace Documents.Domain.Tests;

internal static class TestData
{
    public const string UserId = "user-1";

    public static readonly DateTimeOffset Now = new(2026, 11, 27, 10, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    public static CustomerInfo CompleteCustomer() =>
        CustomerInfo.Create("CUST-001", "Acme Ltd", "IT01234567890", "billing@acme.example", "1 Main Street, Milan").Value;

    /// <summary>2 x 100 EUR with 10% discount and 22% VAT → net 180.00, VAT 39.60, gross 219.60.</summary>
    public static DocumentItem Item() =>
        DocumentItem.Create("SRV-HOST", "Managed hosting", quantity: 2, unitPrice: 100m, discountPercent: 10m, vatRate: 22m).Value;

    public static DocumentContent QuoteContent(DateOnly? validUntil = null, IReadOnlyList<DocumentItem>? items = null) =>
        new(CompleteCustomer(), "EUR", items ?? [Item()], new QuoteTerms(validUntil ?? Today.AddDays(30)));

    public static Quote CompleteQuote() =>
        (Quote)DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", QuoteContent(), UserId, Now).Value;

    public static Quote ApprovedQuote()
    {
        var quote = CompleteQuote();
        quote.Send(UserId, Now);
        quote.Approve(UserId, Now);
        return quote;
    }

    public static DocumentState State(DocumentStatus status) => new(
        Guid.NewGuid(), "QT-2026-000042", status, CompleteCustomer(), "EUR", [Item()], null,
        Now.AddDays(-1), UserId, Now.AddDays(-1), UserId);
}

using Documents.Domain.Common;
using Documents.Domain.Documents;
using static Documents.Domain.Tests.TestData;

namespace Documents.Domain.Tests;

public sealed class DocumentCreationTests
{
    [Fact]
    public void Create_ValidQuote_IsCompleteWithCalculatedTotals()
    {
        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", QuoteContent(), UserId, Now);

        Assert.True(result.IsSuccess);
        var quote = Assert.IsType<Quote>(result.Value);
        Assert.Equal(DocumentStatus.Complete, quote.Status);
        Assert.Equal(Today.AddDays(30), quote.ValidUntil);
        Assert.Equal(180.00m, quote.Totals.Net);
        Assert.Equal(39.60m, quote.Totals.Tax);
        Assert.Equal(219.60m, quote.Totals.Gross);
        Assert.Null(quote.SourceDocumentId);
        Assert.Equal(UserId, quote.CreatedBy);
    }

    [Fact]
    public void Create_QuoteWithoutItems_IsIncomplete()
    {
        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", QuoteContent(items: []), UserId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(DocumentStatus.Incomplete, result.Value.Status);
        Assert.Equal(0m, result.Value.Totals.Gross);
    }

    [Fact]
    public void Create_QuoteWithoutValidity_IsIncomplete()
    {
        var content = QuoteContent() with { Terms = new QuoteTerms(null) };

        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", content, UserId, Now);

        Assert.Equal(DocumentStatus.Incomplete, result.Value.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("EURO")]
    [InlineData("eur")]
    public void Create_WithInvalidCurrency_Fails(string currency)
    {
        var content = QuoteContent() with { Currency = currency };

        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", content, UserId, Now);

        Assert.Equal(DocumentErrors.InvalidCurrency, result.Error);
    }

    [Fact]
    public void Create_WithTermsOfAnotherType_Fails()
    {
        var content = QuoteContent() with { Terms = new ProformaTerms("Bank transfer, 30 days", Today.AddDays(30)) };

        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", content, UserId, Now);

        Assert.Equal("Document.TermsTypeMismatch", result.Error.Code);
    }

    [Fact]
    public void Create_ProformaWithPaymentTerms_IsComplete()
    {
        var content = new DocumentContent(CompleteCustomer(), "EUR", [Item()], new ProformaTerms("Bank transfer, 30 days", Today.AddDays(30)));

        var result = DocumentFactory.Create(DocumentType.Proforma, Guid.NewGuid(), "PF-2026-000001", content, UserId, Now);

        var proforma = Assert.IsType<Proforma>(result.Value);
        Assert.Equal(DocumentStatus.Complete, proforma.Status);
        Assert.Equal("Bank transfer, 30 days", proforma.PaymentTerms);
    }

    [Fact]
    public void Create_WithIncompleteCustomer_IsIncomplete()
    {
        var customer = CustomerInfo.Create(null, "Customer without VAT number", null, null, null).Value;
        var content = QuoteContent() with { Customer = customer };

        var result = DocumentFactory.Create(DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", content, UserId, Now);

        Assert.Equal(DocumentStatus.Incomplete, result.Value.Status);
    }
}

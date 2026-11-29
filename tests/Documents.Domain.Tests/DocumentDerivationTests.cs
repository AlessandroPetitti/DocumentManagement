using Documents.Domain.Documents;
using static Documents.Domain.Tests.TestData;

namespace Documents.Domain.Tests;

public sealed class DocumentDerivationTests
{
    [Fact]
    public void CreateFrom_ApprovedQuote_GeneratesProformaWithCopiedCommercialData()
    {
        var quote = ApprovedQuote();
        var terms = new ProformaTerms("Bank transfer, 30 days from invoice date", Today.AddDays(30));

        var result = DocumentFactory.CreateFrom(quote, DocumentType.Proforma, Guid.NewGuid(), "PF-2026-000001", terms, UserId, Now);

        Assert.True(result.IsSuccess);
        var proforma = Assert.IsType<Proforma>(result.Value);
        Assert.Equal(quote.Id, proforma.SourceDocumentId);
        Assert.Equal(quote.Customer, proforma.Customer);
        Assert.Equal(quote.Items, proforma.Items);
        Assert.Equal(quote.Totals, proforma.Totals);
        Assert.Equal(quote.Currency, proforma.Currency);
        Assert.Equal(DocumentStatus.Complete, proforma.Status);
        Assert.NotEqual(quote.Id, proforma.Id);
    }

    [Fact]
    public void CreateFrom_ApprovedQuoteWithoutTerms_GeneratesIncompleteProforma()
    {
        var result = DocumentFactory.CreateFrom(ApprovedQuote(), DocumentType.Proforma, Guid.NewGuid(), "PF-2026-000001", null, UserId, Now);

        Assert.Equal(DocumentStatus.Incomplete, result.Value.Status);
    }

    [Fact]
    public void CreateFrom_QuoteNotApproved_Fails()
    {
        var quote = CompleteQuote();

        var result = DocumentFactory.CreateFrom(quote, DocumentType.Proforma, Guid.NewGuid(), "PF-2026-000001", null, UserId, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Document.SourceNotApproved", result.Error.Code);
    }

    [Theory]
    [InlineData(DocumentType.Quote, DocumentType.Quote)]
    [InlineData(DocumentType.Proforma, DocumentType.Quote)]
    [InlineData(DocumentType.SalesOrder, DocumentType.Proforma)]
    [InlineData(DocumentType.SalesOrder, DocumentType.Quote)]
    public void CanDerive_AgainstCommercialFlow_IsNotAllowed(DocumentType source, DocumentType target) =>
        Assert.False(DocumentFactory.CanDerive(source, target));

    [Theory]
    [InlineData(DocumentType.Quote, DocumentType.Proforma)]
    [InlineData(DocumentType.Quote, DocumentType.SalesOrder)]
    [InlineData(DocumentType.Proforma, DocumentType.SalesOrder)]
    public void CanDerive_FollowingCommercialFlow_IsAllowed(DocumentType source, DocumentType target) =>
        Assert.True(DocumentFactory.CanDerive(source, target));

    [Fact]
    public void CreateFrom_QuoteToQuote_FailsWithDerivationNotAllowed()
    {
        var result = DocumentFactory.CreateFrom(ApprovedQuote(), DocumentType.Quote, Guid.NewGuid(), "QT-2026-000002", null, UserId, Now);

        Assert.Equal("Document.DerivationNotAllowed", result.Error.Code);
    }
}

using Documents.Domain.Documents;
using static Documents.Domain.Tests.TestData;

namespace Documents.Domain.Tests;

public sealed class DocumentLifecycleTests
{
    [Fact]
    public void Send_CompleteDocument_MovesToSent()
    {
        var quote = CompleteQuote();

        var result = quote.Send("sales-user", Now.AddHours(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(DocumentStatus.Sent, quote.Status);
        Assert.Equal("sales-user", quote.UpdatedBy);
        Assert.Equal(Now.AddHours(1), quote.UpdatedAt);
    }

    [Fact]
    public void Send_IncompleteDocument_FailsWithInvalidTransition()
    {
        var quote = (Quote)DocumentFactory.Create(
            DocumentType.Quote, Guid.NewGuid(), "QT-2026-000001", QuoteContent(items: []), UserId, Now).Value;

        var result = quote.Send(UserId, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Document.InvalidStatusTransition", result.Error.Code);
        Assert.Equal(DocumentStatus.Incomplete, quote.Status);
    }

    [Fact]
    public void Approve_SentDocument_MovesToApproved()
    {
        var quote = Quote.Restore(State(DocumentStatus.Sent), new QuoteTerms(Today.AddDays(10)));

        var result = quote.Approve(UserId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(DocumentStatus.Approved, quote.Status);
    }

    [Theory]
    [InlineData(DocumentStatus.Incomplete)]
    [InlineData(DocumentStatus.Complete)]
    [InlineData(DocumentStatus.Approved)]
    [InlineData(DocumentStatus.Rejected)]
    public void Approve_DocumentNotSent_Fails(DocumentStatus status)
    {
        var quote = Quote.Restore(State(status), new QuoteTerms(Today.AddDays(10)));

        var result = quote.Approve(UserId, Now);

        Assert.Equal("Document.InvalidStatusTransition", result.Error.Code);
        Assert.Equal(status, quote.Status);
    }

    [Fact]
    public void Update_SentDocument_FailsBecauseNotEditable()
    {
        var quote = Quote.Restore(State(DocumentStatus.Sent), new QuoteTerms(Today.AddDays(10)));

        var result = quote.Update(QuoteContent(), UserId, Now);

        Assert.Equal("Document.NotEditable", result.Error.Code);
    }

    [Fact]
    public void Update_RemovingAllItems_MovesBackToIncomplete()
    {
        var quote = CompleteQuote();
        Assert.Equal(DocumentStatus.Complete, quote.Status);

        var result = quote.Update(QuoteContent(items: []), UserId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(DocumentStatus.Incomplete, quote.Status);
        Assert.Empty(quote.Items);
    }
}

using Documents.Application.Abstractions;
using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Common;
using Documents.Domain.Documents;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using static Documents.Application.Tests.TestData;

namespace Documents.Application.Tests;

public sealed class GenerateDocumentCommandHandlerTests
{
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly IDocumentNumberGenerator _numberGenerator = Substitute.For<IDocumentNumberGenerator>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly GenerateDocumentCommandHandler _handler;

    public GenerateDocumentCommandHandlerTests()
    {
        _currentUser.UserId.Returns(UserId);
        _numberGenerator.NextAsync(DocumentType.Proforma, 2026, Arg.Any<CancellationToken>()).Returns("PF-2026-000003");

        _handler = new GenerateDocumentCommandHandler(
            _repository, _numberGenerator, _currentUser, new FakeTimeProvider(Now),
            NullLogger<GenerateDocumentCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ApprovedQuote_GeneratesProformaLinkedToSource()
    {
        var quote = Quote(DocumentStatus.Approved);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);
        var command = new GenerateDocumentCommand(
            quote.Id, DocumentType.Proforma, new DocumentTermsDto(PaymentTerms: "Bank transfer, 30 days", PaymentDueDate: Today.AddDays(30)));

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value;
        Assert.Equal(DocumentType.Proforma, dto.Type);
        Assert.Equal("PF-2026-000003", dto.Number);
        Assert.Equal(quote.Id, dto.SourceDocumentId);
        Assert.Equal(DocumentStatus.Complete, dto.Status);
        Assert.Equal(quote.Totals.Gross, dto.TotalGross);
        Assert.Equal("Bank transfer, 30 days", dto.Terms.PaymentTerms);

        await _repository.Received(1).AddAsync(
            Arg.Is<Document>(d => d is Proforma && d.SourceDocumentId == quote.Id), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(DocumentStatus.Incomplete)]
    [InlineData(DocumentStatus.Complete)]
    [InlineData(DocumentStatus.Sent)]
    [InlineData(DocumentStatus.Rejected)]
    public async Task Handle_SourceNotApproved_FailsWithoutConsumingNumber(DocumentStatus status)
    {
        var quote = Quote(status);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);

        var result = await _handler.HandleAsync(new GenerateDocumentCommand(quote.Id, DocumentType.Proforma, null), CancellationToken.None);

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("Document.SourceNotApproved", result.Error.Code);
        await _numberGenerator.DidNotReceiveWithAnyArgs().NextAsync(default, default, default);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Handle_UnknownSource_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(
            new GenerateDocumentCommand(Guid.NewGuid(), DocumentType.Proforma, null), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}

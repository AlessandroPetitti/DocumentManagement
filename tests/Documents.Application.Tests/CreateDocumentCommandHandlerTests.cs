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

public sealed class CreateDocumentCommandHandlerTests
{
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly IDocumentNumberGenerator _numberGenerator = Substitute.For<IDocumentNumberGenerator>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly CreateDocumentCommandHandler _handler;

    public CreateDocumentCommandHandlerTests()
    {
        _currentUser.UserId.Returns(UserId);
        _numberGenerator.NextAsync(DocumentType.Quote, 2026, Arg.Any<CancellationToken>()).Returns("QT-2026-000007");

        _handler = new CreateDocumentCommandHandler(
            _repository, _numberGenerator, _currentUser, new FakeTimeProvider(Now),
            NullLogger<CreateDocumentCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidQuote_PersistsCompleteQuoteAndReturnsDto()
    {
        var result = await _handler.HandleAsync(CreateQuoteCommand(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value;
        Assert.Equal("QT-2026-000007", dto.Number);
        Assert.Equal(DocumentType.Quote, dto.Type);
        Assert.Equal(DocumentStatus.Complete, dto.Status);
        Assert.Equal("EUR", dto.Currency);
        Assert.Equal(200m, dto.TotalNet);
        Assert.Equal(44m, dto.TotalTax);
        Assert.Equal(244m, dto.TotalGross);
        Assert.Equal(Today.AddDays(30), dto.Terms.ValidUntil);
        Assert.Equal(UserId, dto.CreatedBy);
        Assert.Equal(Now, dto.CreatedAt);

        await _repository.Received(1).AddAsync(
            Arg.Is<Document>(d => d is Quote && d.Id == dto.Id && d.Number == "QT-2026-000007"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TermsNotPertinentToType_FailsWithoutConsumingNumberOrPersisting()
    {
        var command = CreateQuoteCommand(new DocumentTermsDto(ValidUntil: Today.AddDays(30), PaymentTerms: "Bank transfer, 30 days"));

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Document.TermsNotAllowed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        await _numberGenerator.DidNotReceiveWithAnyArgs().NextAsync(default, default, default);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Handle_InvalidItems_ReturnsAllDomainErrors()
    {
        var command = CreateQuoteCommand() with { Items = [Item(quantity: 0), Item(unitPrice: -5)] };

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        Assert.Contains(result.Errors, e => e.Code == "Item.InvalidQuantity");
        Assert.Contains(result.Errors, e => e.Code == "Item.InvalidUnitPrice");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}

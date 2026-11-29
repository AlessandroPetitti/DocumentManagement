using Documents.Application.Abstractions;
using Documents.Application.Documents.Commands;
using Documents.Domain.Common;
using Documents.Domain.Documents;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using static Documents.Application.Tests.TestData;

namespace Documents.Application.Tests;

public sealed class UpdateAndStatusCommandHandlerTests
{
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _time = new(Now);

    public UpdateAndStatusCommandHandlerTests() => _currentUser.UserId.Returns(UserId);

    private UpdateDocumentCommandHandler UpdateHandler() =>
        new(_repository, _currentUser, _time, NullLogger<UpdateDocumentCommandHandler>.Instance);

    private ChangeDocumentStatusCommandHandler StatusHandler() =>
        new(_repository, _currentUser, _time, NullLogger<ChangeDocumentStatusCommandHandler>.Instance);

    private static UpdateDocumentCommand UpdateCommand(Guid id) =>
        new(id, Customer(), "EUR", [Item(quantity: 5)], new(ValidUntil: Today.AddDays(60)));

    [Fact]
    public async Task Update_ValidCommand_UpdatesAndPersistsDocument()
    {
        var quote = Quote(DocumentStatus.Complete);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);

        var result = await UpdateHandler().HandleAsync(UpdateCommand(quote.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(500m, result.Value.TotalNet);
        Assert.Equal(UserId, result.Value.UpdatedBy);
        await _repository.Received(1).UpdateAsync(quote, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_UnknownDocument_ReturnsNotFound()
    {
        var result = await UpdateHandler().HandleAsync(UpdateCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Update_SentDocument_ReturnsBusinessRuleError()
    {
        var quote = Quote(DocumentStatus.Sent);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);

        var result = await UpdateHandler().HandleAsync(UpdateCommand(quote.Id), CancellationToken.None);

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("Document.NotEditable", result.Error.Code);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task Send_CompleteDocument_PersistsSentStatus()
    {
        var quote = Quote(DocumentStatus.Complete);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);

        var result = await StatusHandler().HandleAsync(
            new ChangeDocumentStatusCommand(quote.Id, DocumentStatusAction.Send), CancellationToken.None);

        Assert.Equal(DocumentStatus.Sent, result.Value.Status);
        await _repository.Received(1).UpdateAsync(quote, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Approve_DocumentInInvalidStatus_ReturnsBusinessRuleError()
    {
        var quote = Quote(DocumentStatus.Complete);
        _repository.GetByIdAsync(quote.Id, Arg.Any<CancellationToken>()).Returns(quote);

        var result = await StatusHandler().HandleAsync(
            new ChangeDocumentStatusCommand(quote.Id, DocumentStatusAction.Approve), CancellationToken.None);

        Assert.Equal("Document.InvalidStatusTransition", result.Error.Code);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}

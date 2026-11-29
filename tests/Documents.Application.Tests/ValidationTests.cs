using Documents.Application.Abstractions;
using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using Documents.Application.Documents.Validation;
using Documents.Domain.Common;
using Documents.Domain.Documents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using static Documents.Application.Tests.TestData;

namespace Documents.Application.Tests;

public sealed class ValidationTests
{
    private readonly CreateDocumentCommandValidator _createValidator = new();

    [Fact]
    public void CreateValidator_ValidCommand_HasNoErrors()
    {
        var result = _createValidator.Validate(CreateQuoteCommand());

        Assert.True(result.IsValid);
    }

    public static TheoryData<CreateDocumentCommand, string> InvalidCommands() => new()
    {
        { CreateQuoteCommand() with { Customer = Customer() with { Name = "" } }, "Customer.Name" },
        { CreateQuoteCommand() with { Customer = Customer() with { Email = "not-an-email" } }, "Customer.Email" },
        { CreateQuoteCommand() with { Currency = "EURO" }, "Currency" },
        { CreateQuoteCommand() with { Items = [Item(quantity: 0)] }, "Items[0].Quantity" },
        { CreateQuoteCommand() with { Items = [Item(vatRate: 150)] }, "Items[0].VatRate" },
        { CreateQuoteCommand() with { Type = (DocumentType)99 }, "Type" }
    };

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public void CreateValidator_InvalidInput_ReportsFieldError(CreateDocumentCommand command, string expectedProperty)
    {
        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    [Theory]
    [InlineData(0, 20, "Page")]
    [InlineData(1, 0, "PageSize")]
    [InlineData(1, 101, "PageSize")]
    public void SearchValidator_InvalidPaging_ReportsError(int page, int pageSize, string expectedProperty)
    {
        var result = new SearchDocumentsQueryValidator().Validate(new SearchDocumentsQuery(Page: page, PageSize: pageSize));

        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    /// <summary>Verifies the pipeline registered in DI: an invalid command never reaches the handler.</summary>
    [Fact]
    public async Task Pipeline_InvalidCommand_IsRejectedBeforeReachingRepository()
    {
        var repository = Substitute.For<IDocumentRepository>();
        var numberGenerator = Substitute.For<IDocumentNumberGenerator>();
        await using var provider = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddApplication()
            .AddSingleton(repository)
            .AddSingleton(numberGenerator)
            .AddSingleton(Substitute.For<ICurrentUser>())
            .BuildServiceProvider();

        var handler = provider.GetRequiredService<ICommandHandler<CreateDocumentCommand, DocumentDto>>();
        var command = CreateQuoteCommand() with { Currency = "", Items = [Item(quantity: -1)] };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.All(result.Errors, e => Assert.Equal(ErrorType.Validation, e.Type));
        Assert.Contains(result.Errors, e => e.Code == "Currency");
        Assert.Contains(result.Errors, e => e.Code == "Items[0].Quantity");
        await numberGenerator.DidNotReceiveWithAnyArgs().NextAsync(default, default, default);
        await repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}

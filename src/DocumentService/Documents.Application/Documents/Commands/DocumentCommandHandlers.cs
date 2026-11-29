using Documents.Application.Abstractions;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Mapping;
using Documents.Domain.Common;
using Documents.Domain.Documents;
using Microsoft.Extensions.Logging;

namespace Documents.Application.Documents.Commands;

internal sealed class CreateDocumentCommandHandler(
    IDocumentRepository repository,
    IDocumentNumberGenerator numberGenerator,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<CreateDocumentCommandHandler> logger) : ICommandHandler<CreateDocumentCommand, DocumentDto>
{
    public async Task<Result<DocumentDto>> HandleAsync(CreateDocumentCommand command, CancellationToken cancellationToken)
    {
        // Extension point – Customer Service integration (analysis §1.3), not implemented in this conceptual version:
        // the client would send only customer.customerId; the handler would call a ICustomerServiceClient
        // (typed HttpClient registered in Infrastructure, with timeout and retries for this idempotent GET)
        // and build the CustomerInfo snapshot from its response. A missing customer would become a NotFound
        // or Validation error; an unreachable service an error mapped to 503.
        var content = DocumentInputMapper.ToContent(command.Type, command);
        if (content.IsFailure)
        {
            return Result.Failure<DocumentDto>(content.Errors);
        }

        var now = timeProvider.GetUtcNow();
        var number = await numberGenerator.NextAsync(command.Type, now.Year, cancellationToken);

        var created = DocumentFactory.Create(command.Type, Guid.CreateVersion7(), number, content.Value, currentUser.UserId, now);
        if (created.IsFailure)
        {
            return Result.Failure<DocumentDto>(created.Errors);
        }

        var document = created.Value;
        await repository.AddAsync(document, cancellationToken);

        logger.LogInformation(
            "Created document {DocumentId} ({DocumentNumber}, {DocumentType}) in status {Status}",
            document.Id, document.Number, document.Type, document.Status);

        return DocumentMapper.ToDto(document);
    }
}

internal sealed class UpdateDocumentCommandHandler(
    IDocumentRepository repository,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<UpdateDocumentCommandHandler> logger) : ICommandHandler<UpdateDocumentCommand, DocumentDto>
{
    public async Task<Result<DocumentDto>> HandleAsync(UpdateDocumentCommand command, CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(command.DocumentId, cancellationToken);
        if (document is null)
        {
            return ApplicationErrors.DocumentNotFound(command.DocumentId);
        }

        var content = DocumentInputMapper.ToContent(document.Type, command);
        if (content.IsFailure)
        {
            return Result.Failure<DocumentDto>(content.Errors);
        }

        var update = document.Update(content.Value, currentUser.UserId, timeProvider.GetUtcNow());
        if (update.IsFailure)
        {
            return Result.Failure<DocumentDto>(update.Errors);
        }

        await repository.UpdateAsync(document, cancellationToken);

        logger.LogInformation("Updated document {DocumentId}, status {Status}", document.Id, document.Status);

        return DocumentMapper.ToDto(document);
    }
}

internal sealed class GenerateDocumentCommandHandler(
    IDocumentRepository repository,
    IDocumentNumberGenerator numberGenerator,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<GenerateDocumentCommandHandler> logger) : ICommandHandler<GenerateDocumentCommand, DocumentDto>
{
    public async Task<Result<DocumentDto>> HandleAsync(GenerateDocumentCommand command, CancellationToken cancellationToken)
    {
        var source = await repository.GetByIdAsync(command.SourceDocumentId, cancellationToken);
        if (source is null)
        {
            return ApplicationErrors.DocumentNotFound(command.SourceDocumentId);
        }

        // Domain rules are checked before consuming a progressive number.
        var derivationCheck = DocumentFactory.EnsureCanDerive(source, command.TargetType);
        if (derivationCheck.IsFailure)
        {
            return Result.Failure<DocumentDto>(derivationCheck.Errors);
        }

        var terms = DocumentInputMapper.ToTerms(command.TargetType, command.Terms);
        if (terms.IsFailure)
        {
            return Result.Failure<DocumentDto>(terms.Errors);
        }

        var now = timeProvider.GetUtcNow();
        var number = await numberGenerator.NextAsync(command.TargetType, now.Year, cancellationToken);
        var generated = DocumentFactory.CreateFrom(
            source, command.TargetType, Guid.CreateVersion7(), number, terms.Value, currentUser.UserId, now);
        if (generated.IsFailure)
        {
            return Result.Failure<DocumentDto>(generated.Errors);
        }

        var document = generated.Value;
        await repository.AddAsync(document, cancellationToken);

        logger.LogInformation(
            "Generated document {DocumentId} ({DocumentNumber}, {DocumentType}) from {SourceDocumentId}",
            document.Id, document.Number, document.Type, source.Id);

        return DocumentMapper.ToDto(document);
    }
}

internal sealed class ChangeDocumentStatusCommandHandler(
    IDocumentRepository repository,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<ChangeDocumentStatusCommandHandler> logger) : ICommandHandler<ChangeDocumentStatusCommand, DocumentDto>
{
    public async Task<Result<DocumentDto>> HandleAsync(ChangeDocumentStatusCommand command, CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(command.DocumentId, cancellationToken);
        if (document is null)
        {
            return ApplicationErrors.DocumentNotFound(command.DocumentId);
        }

        var previousStatus = document.Status;
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var transition = command.Action switch
        {
            DocumentStatusAction.Send => document.Send(userId, now),
            DocumentStatusAction.Approve => document.Approve(userId, now),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.Action, "Unsupported action.")
        };

        if (transition.IsFailure)
        {
            return Result.Failure<DocumentDto>(transition.Errors);
        }

        await repository.UpdateAsync(document, cancellationToken);

        // Extension point – asynchronous notification (analysis §1.3), not implemented in this conceptual version:
        // when a document is approved, a DocumentApproved event (id, number, type, customer) would be written to an
        // "outbox" collection in the same MongoDB transaction as the document update. A background service would then
        // publish it to the message broker, where the Notification Service consumes it to inform the customer.
        // The outbox keeps the approval independent from the availability of the broker and of the Notification Service.

        logger.LogInformation(
            "Document {DocumentId}: status {PreviousStatus} -> {Status}",
            document.Id, previousStatus, document.Status);

        return DocumentMapper.ToDto(document);
    }
}

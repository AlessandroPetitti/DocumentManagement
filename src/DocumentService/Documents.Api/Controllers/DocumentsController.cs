using Documents.Api.Common;
using Documents.Api.Contracts;
using Documents.Api.Security;
using Documents.Application.Abstractions;
using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Documents.Api.Controllers;

/// <summary>
/// Management of commercial documents (quotes, proforma invoices, sales orders).
/// CQRS handlers are injected per action, so each endpoint depends only on its own use case.
/// </summary>
[Route("api/v1/documents")]
[Authorize(Policy = Policies.DocumentsRead)]
public sealed class DocumentsController : ApiControllerBase
{
    /// <summary>Paged document search.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<DocumentSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery] SearchDocumentsRequest request,
        [FromServices] IQueryHandler<SearchDocumentsQuery, PagedResult<DocumentSummaryDto>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result);
    }

    /// <summary>Document details.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromServices] IQueryHandler<GetDocumentByIdQuery, DocumentDto> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetDocumentByIdQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result);
    }

    /// <summary>Creates a new document. The initial status is Complete if all mandatory information is present, otherwise Incomplete.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.DocumentsWrite)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        CreateDocumentRequest request,
        [FromServices] ICommandHandler<CreateDocumentCommand, DocumentDto> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? CreatedAtGetById(result.Value) : Problem(result);
    }

    /// <summary>Updates the content of a document.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.DocumentsWrite)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDocumentRequest request,
        [FromServices] ICommandHandler<UpdateDocumentCommand, DocumentDto> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result);
    }

    /// <summary>Generates a new document from the given one (e.g. Quote → Proforma → SalesOrder).</summary>
    [HttpPost("{id:guid}/derived-documents")]
    [Authorize(Policy = Policies.DocumentsWrite)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Generate(
        Guid id,
        GenerateDocumentRequest request,
        [FromServices] ICommandHandler<GenerateDocumentCommand, DocumentDto> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id), cancellationToken);
        return result.IsSuccess ? CreatedAtGetById(result.Value) : Problem(result);
    }

    /// <summary>Sends the document to the recipient (Complete → Sent).</summary>
    [HttpPost("{id:guid}/send")]
    [Authorize(Policy = Policies.DocumentsWrite)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<IActionResult> Send(
        Guid id,
        [FromServices] ICommandHandler<ChangeDocumentStatusCommand, DocumentDto> handler,
        CancellationToken cancellationToken) =>
        ChangeStatus(id, DocumentStatusAction.Send, handler, cancellationToken);

    /// <summary>Approves the document (Sent → Approved).</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.DocumentsApprove)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<IActionResult> Approve(
        Guid id,
        [FromServices] ICommandHandler<ChangeDocumentStatusCommand, DocumentDto> handler,
        CancellationToken cancellationToken) =>
        ChangeStatus(id, DocumentStatusAction.Approve, handler, cancellationToken);

    private async Task<IActionResult> ChangeStatus(
        Guid id,
        DocumentStatusAction action,
        ICommandHandler<ChangeDocumentStatusCommand, DocumentDto> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ChangeDocumentStatusCommand(id, action), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result);
    }

    private CreatedAtActionResult CreatedAtGetById(DocumentDto document) =>
        CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
}

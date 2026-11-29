using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using Documents.Domain.Documents;

namespace Documents.Api.Contracts;

/// <summary>Creation of a new document.</summary>
/// <param name="Type">Document type: Quote, Proforma, SalesOrder.</param>
/// <param name="Customer">Customer commercial data (snapshot taken at creation time).</param>
/// <param name="Currency">ISO 4217 currency (e.g. EUR).</param>
/// <param name="Items">Document line items; they can also be added later.</param>
/// <param name="Terms">Type-specific terms.</param>
public sealed record CreateDocumentRequest(
    DocumentType Type,
    CustomerDto Customer,
    string Currency,
    IReadOnlyList<DocumentItemInput> Items,
    DocumentTermsDto? Terms)
{
    public CreateDocumentCommand ToCommand() => new(Type, Customer, Currency, Items ?? [], Terms);
}

/// <summary>Full update of a document's content (allowed in Incomplete or Complete status).</summary>
/// <param name="Customer">Customer commercial data.</param>
/// <param name="Currency">ISO 4217 currency.</param>
/// <param name="Items">Document line items.</param>
/// <param name="Terms">Type-specific terms.</param>
public sealed record UpdateDocumentRequest(
    CustomerDto Customer,
    string Currency,
    IReadOnlyList<DocumentItemInput> Items,
    DocumentTermsDto? Terms)
{
    public UpdateDocumentCommand ToCommand(Guid documentId) => new(documentId, Customer, Currency, Items ?? [], Terms);
}

/// <summary>Generation of a derived document.</summary>
/// <param name="TargetType">Type of the document to generate.</param>
/// <param name="Terms">Terms of the generated document (optional).</param>
public sealed record GenerateDocumentRequest(DocumentType TargetType, DocumentTermsDto? Terms)
{
    public GenerateDocumentCommand ToCommand(Guid sourceDocumentId) => new(sourceDocumentId, TargetType, Terms);
}

/// <summary>Search criteria (query string), combined with AND.</summary>
public sealed class SearchDocumentsRequest
{
    public DocumentType? Type { get; init; }
    public DocumentStatus? Status { get; init; }

    /// <summary>Partial, case-insensitive match.</summary>
    public string? CustomerName { get; init; }

    /// <summary>Returns the documents generated from this document.</summary>
    public Guid? SourceDocumentId { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = SearchDocumentsQuery.DefaultPageSize;

    public SearchDocumentsQuery ToQuery() => new(Type, Status, CustomerName, SourceDocumentId, Page, PageSize);
}

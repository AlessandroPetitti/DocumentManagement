using Documents.Domain.Documents;

namespace Documents.Application.Documents.Dtos;

/// <summary>Customer commercial data (input and output).</summary>
public sealed record CustomerDto(
    string? CustomerId,
    string Name,
    string? VatNumber,
    string? Email,
    string? Address);

/// <summary>
/// Type-specific terms (input and output). Only the fields relevant to the
/// document type are allowed:
/// <list type="bullet">
/// <item>Quote: <c>validUntil</c></item>
/// <item>Proforma: <c>paymentTerms</c>, <c>paymentDueDate</c></item>
/// <item>SalesOrder: <c>expectedDeliveryDate</c>, <c>shippingAddress</c></item>
/// </list>
/// </summary>
public sealed record DocumentTermsDto(
    DateOnly? ValidUntil = null,
    string? PaymentTerms = null,
    DateOnly? PaymentDueDate = null,
    DateOnly? ExpectedDeliveryDate = null,
    string? ShippingAddress = null);

/// <summary>Document line item (input).</summary>
public sealed record DocumentItemInput(
    string? ProductCode,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal VatRate);

/// <summary>Document line item (output), with calculated amounts.</summary>
public sealed record DocumentItemDto(
    string? ProductCode,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal VatRate,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount);

/// <summary>Full document details.</summary>
public sealed record DocumentDto(
    Guid Id,
    string Number,
    DocumentType Type,
    DocumentStatus Status,
    CustomerDto Customer,
    string Currency,
    IReadOnlyList<DocumentItemDto> Items,
    decimal TotalNet,
    decimal TotalTax,
    decimal TotalGross,
    DocumentTermsDto Terms,
    Guid? SourceDocumentId,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset UpdatedAt,
    string UpdatedBy);

/// <summary>Compact model for lists and searches.</summary>
public sealed record DocumentSummaryDto(
    Guid Id,
    string Number,
    DocumentType Type,
    DocumentStatus Status,
    string? CustomerId,
    string CustomerName,
    string Currency,
    decimal TotalGross,
    Guid? SourceDocumentId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Page of results.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

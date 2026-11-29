using Documents.Domain.Documents;
using MongoDB.Bson.Serialization.Attributes;

namespace Documents.Infrastructure.Persistence;

/// <summary>
/// Persistence model of the <c>documents</c> collection. All document types share the
/// same collection and are told apart by the <c>type</c> field; customer, line items and totals are embedded.
/// The domain does not depend on this model: the conversion happens in <see cref="DocumentRecordMapper"/>.
/// </summary>
internal sealed class DocumentRecord
{
    [BsonId]
    public Guid Id { get; init; }
    public string Number { get; init; } = string.Empty;
    public DocumentType Type { get; init; }
    public DocumentStatus Status { get; init; }
    public CustomerRecord Customer { get; init; } = new();
    public string Currency { get; init; } = string.Empty;
    public List<DocumentItemRecord> Items { get; init; } = [];
    public decimal TotalNet { get; init; }
    public decimal TotalTax { get; init; }
    public decimal TotalGross { get; init; }
    public DocumentTermsRecord Terms { get; init; } = new();
    public Guid? SourceDocumentId { get; init; }
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime UpdatedAt { get; init; }
    public string UpdatedBy { get; init; } = string.Empty;
}

internal sealed class CustomerRecord
{
    /// <summary>Reference to the customer master data (<c>customer.id</c> field).</summary>
    [BsonElement("id")]
    public string? CustomerId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? VatNumber { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
}

internal sealed class DocumentItemRecord
{
    public string? ProductCode { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal DiscountPercent { get; init; }
    public decimal VatRate { get; init; }
    public decimal NetAmount { get; init; }
    public decimal TaxAmount { get; init; }
}

/// <summary>Type-specific terms: only the fields of the document's type are set.</summary>
internal sealed class DocumentTermsRecord
{
    public DateTime? ValidUntil { get; init; }
    public string? PaymentTerms { get; init; }
    public DateTime? PaymentDueDate { get; init; }
    public DateTime? ExpectedDeliveryDate { get; init; }
    public string? ShippingAddress { get; init; }
}

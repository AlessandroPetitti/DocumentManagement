namespace Documents.Domain.Documents;

/// <summary>
/// Terms specific to the document type. Each <see cref="Document"/> subtype
/// only accepts its own terms.
/// </summary>
public abstract record DocumentTerms;

/// <summary>Quote terms.</summary>
public sealed record QuoteTerms(DateOnly? ValidUntil) : DocumentTerms;

/// <summary>Proforma invoice terms.</summary>
public sealed record ProformaTerms(string? PaymentTerms, DateOnly? PaymentDueDate) : DocumentTerms;

/// <summary>Sales order terms.</summary>
public sealed record SalesOrderTerms(DateOnly? ExpectedDeliveryDate, string? ShippingAddress) : DocumentTerms;

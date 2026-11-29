using Documents.Application.Documents.Dtos;
using Documents.Domain.Documents;

namespace Documents.Application.Documents.Mapping;

/// <summary>Mapping from the domain aggregate to the exposed DTOs.</summary>
public static class DocumentMapper
{
    public static DocumentDto ToDto(Document document) => new(
        document.Id,
        document.Number,
        document.Type,
        document.Status,
        ToDto(document.Customer),
        document.Currency,
        document.Items.Select(ToDto).ToList(),
        document.Totals.Net,
        document.Totals.Tax,
        document.Totals.Gross,
        ToDto(document.Terms),
        document.SourceDocumentId,
        document.CreatedAt,
        document.CreatedBy,
        document.UpdatedAt,
        document.UpdatedBy);

    private static CustomerDto ToDto(CustomerInfo customer) =>
        new(customer.CustomerId, customer.Name, customer.VatNumber, customer.Email, customer.Address);

    private static DocumentItemDto ToDto(DocumentItem item) => new(
        item.ProductCode, item.Description, item.Quantity, item.UnitPrice, item.DiscountPercent, item.VatRate,
        item.NetAmount, item.TaxAmount, item.GrossAmount);

    private static DocumentTermsDto ToDto(DocumentTerms terms) => terms switch
    {
        QuoteTerms q => new DocumentTermsDto(ValidUntil: q.ValidUntil),
        ProformaTerms p => new DocumentTermsDto(PaymentTerms: p.PaymentTerms, PaymentDueDate: p.PaymentDueDate),
        SalesOrderTerms s => new DocumentTermsDto(ExpectedDeliveryDate: s.ExpectedDeliveryDate, ShippingAddress: s.ShippingAddress),
        _ => throw new ArgumentOutOfRangeException(nameof(terms), terms.GetType().Name, "Unsupported terms.")
    };
}

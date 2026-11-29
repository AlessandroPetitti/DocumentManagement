using Documents.Application.Documents.Dtos;
using Documents.Domain.Documents;

namespace Documents.Infrastructure.Persistence;

/// <summary>Conversions between the persistence model, the domain aggregate and the read models.</summary>
internal static class DocumentRecordMapper
{
    public static DocumentRecord ToRecord(Document document) => new()
    {
        Id = document.Id,
        Number = document.Number,
        Type = document.Type,
        Status = document.Status,
        Customer = new CustomerRecord
        {
            CustomerId = document.Customer.CustomerId,
            Name = document.Customer.Name,
            VatNumber = document.Customer.VatNumber,
            Email = document.Customer.Email,
            Address = document.Customer.Address
        },
        Currency = document.Currency,
        Items = document.Items.Select(i => new DocumentItemRecord
        {
            ProductCode = i.ProductCode,
            Description = i.Description,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            DiscountPercent = i.DiscountPercent,
            VatRate = i.VatRate,
            NetAmount = i.NetAmount,
            TaxAmount = i.TaxAmount
        }).ToList(),
        TotalNet = document.Totals.Net,
        TotalTax = document.Totals.Tax,
        TotalGross = document.Totals.Gross,
        Terms = ToRecord(document.Terms),
        SourceDocumentId = document.SourceDocumentId,
        CreatedAt = document.CreatedAt.UtcDateTime,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt.UtcDateTime,
        UpdatedBy = document.UpdatedBy
    };

    /// <summary>
    /// Rebuilds the aggregate. Value objects are recreated through their factories:
    /// invalid persisted data is a data integrity error and throws an exception.
    /// </summary>
    public static Document ToDomain(DocumentRecord record)
    {
        var customer = CustomerInfo.Create(
            record.Customer.CustomerId, record.Customer.Name, record.Customer.VatNumber,
            record.Customer.Email, record.Customer.Address).Value;

        var items = record.Items
            .Select(i => DocumentItem.Create(i.ProductCode, i.Description, i.Quantity, i.UnitPrice, i.DiscountPercent, i.VatRate).Value)
            .ToList();

        var state = new DocumentState(
            record.Id, record.Number, record.Status, customer, record.Currency, items, record.SourceDocumentId,
            AsUtc(record.CreatedAt), record.CreatedBy, AsUtc(record.UpdatedAt), record.UpdatedBy);

        var terms = record.Terms;
        return record.Type switch
        {
            DocumentType.Quote => Quote.Restore(state, new QuoteTerms(ToDate(terms.ValidUntil))),
            DocumentType.Proforma => Proforma.Restore(state, new ProformaTerms(terms.PaymentTerms, ToDate(terms.PaymentDueDate))),
            DocumentType.SalesOrder => SalesOrder.Restore(state, new SalesOrderTerms(ToDate(terms.ExpectedDeliveryDate), terms.ShippingAddress)),
            _ => throw new InvalidOperationException($"Unsupported document type: {record.Type}.")
        };
    }

    public static DocumentDto ToDto(DocumentRecord record) => new(
        record.Id,
        record.Number,
        record.Type,
        record.Status,
        new CustomerDto(record.Customer.CustomerId, record.Customer.Name, record.Customer.VatNumber, record.Customer.Email, record.Customer.Address),
        record.Currency,
        record.Items.Select(i => new DocumentItemDto(
            i.ProductCode, i.Description, i.Quantity, i.UnitPrice, i.DiscountPercent, i.VatRate,
            i.NetAmount, i.TaxAmount, i.NetAmount + i.TaxAmount)).ToList(),
        record.TotalNet,
        record.TotalTax,
        record.TotalGross,
        new DocumentTermsDto(
            ToDate(record.Terms.ValidUntil), record.Terms.PaymentTerms, ToDate(record.Terms.PaymentDueDate),
            ToDate(record.Terms.ExpectedDeliveryDate), record.Terms.ShippingAddress),
        record.SourceDocumentId,
        AsUtc(record.CreatedAt),
        record.CreatedBy,
        AsUtc(record.UpdatedAt),
        record.UpdatedBy);

    public static DocumentSummaryDto ToSummaryDto(DocumentRecord record) => new(
        record.Id,
        record.Number,
        record.Type,
        record.Status,
        record.Customer.CustomerId,
        record.Customer.Name,
        record.Currency,
        record.TotalGross,
        record.SourceDocumentId,
        AsUtc(record.CreatedAt),
        AsUtc(record.UpdatedAt));

    private static DocumentTermsRecord ToRecord(DocumentTerms terms) => terms switch
    {
        QuoteTerms q => new DocumentTermsRecord { ValidUntil = ToDateTime(q.ValidUntil) },
        ProformaTerms p => new DocumentTermsRecord { PaymentTerms = p.PaymentTerms, PaymentDueDate = ToDateTime(p.PaymentDueDate) },
        SalesOrderTerms s => new DocumentTermsRecord { ExpectedDeliveryDate = ToDateTime(s.ExpectedDeliveryDate), ShippingAddress = s.ShippingAddress },
        _ => throw new InvalidOperationException($"Unsupported terms: {terms.GetType().Name}.")
    };

    private static DateTime? ToDateTime(DateOnly? date) =>
        date?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    private static DateOnly? ToDate(DateTime? dateTime) =>
        dateTime is { } value ? DateOnly.FromDateTime(value) : null;

    private static DateTimeOffset AsUtc(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));
}

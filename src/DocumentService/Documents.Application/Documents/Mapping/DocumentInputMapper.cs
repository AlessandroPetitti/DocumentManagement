using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Common;
using Documents.Domain.Documents;

namespace Documents.Application.Documents.Mapping;

/// <summary>
/// Mapping from input DTOs to domain value objects. Invariants are enforced by the
/// value object factories, which return a <see cref="Result"/>.
/// </summary>
internal static class DocumentInputMapper
{
    public static Result<DocumentContent> ToContent(DocumentType type, IDocumentContentInput input)
    {
        var customer = CustomerInfo.Create(
            input.Customer.CustomerId, input.Customer.Name, input.Customer.VatNumber, input.Customer.Email, input.Customer.Address);

        var items = input.Items
            .Select(i => DocumentItem.Create(i.ProductCode, i.Description, i.Quantity, i.UnitPrice, i.DiscountPercent, i.VatRate))
            .ToList();

        var terms = ToTerms(type, input.Terms);

        var outcome = Result.Combine([customer, terms, .. items]);
        if (outcome.IsFailure)
        {
            return Result.Failure<DocumentContent>(outcome.Errors);
        }

        return new DocumentContent(
            customer.Value,
            input.Currency.Trim().ToUpperInvariant(),
            items.Select(i => i.Value).ToList(),
            terms.Value);
    }

    /// <summary>
    /// Converts the generic terms into the terms of the given document type,
    /// rejecting fields that are not relevant to it.
    /// </summary>
    public static Result<DocumentTerms> ToTerms(DocumentType type, DocumentTermsDto? input)
    {
        if (input is null)
        {
            return DocumentFactory.EmptyTermsFor(type);
        }

        var notAllowed = type switch
        {
            DocumentType.Quote => NotAllowed(type,
                (nameof(input.PaymentTerms), input.PaymentTerms), (nameof(input.PaymentDueDate), input.PaymentDueDate),
                (nameof(input.ExpectedDeliveryDate), input.ExpectedDeliveryDate), (nameof(input.ShippingAddress), input.ShippingAddress)),
            DocumentType.Proforma => NotAllowed(type,
                (nameof(input.ValidUntil), input.ValidUntil),
                (nameof(input.ExpectedDeliveryDate), input.ExpectedDeliveryDate), (nameof(input.ShippingAddress), input.ShippingAddress)),
            DocumentType.SalesOrder => NotAllowed(type,
                (nameof(input.ValidUntil), input.ValidUntil),
                (nameof(input.PaymentTerms), input.PaymentTerms), (nameof(input.PaymentDueDate), input.PaymentDueDate)),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported document type.")
        };

        if (notAllowed.Count > 0)
        {
            return Result.Failure<DocumentTerms>(notAllowed);
        }

        return type switch
        {
            DocumentType.Quote => new QuoteTerms(input.ValidUntil),
            DocumentType.Proforma => new ProformaTerms(input.PaymentTerms, input.PaymentDueDate),
            _ => new SalesOrderTerms(input.ExpectedDeliveryDate, input.ShippingAddress)
        };
    }

    private static List<Error> NotAllowed(DocumentType type, params (string Field, object? Value)[] fields) =>
        fields
            .Where(f => f.Value is not null)
            .Select(f => DocumentErrors.TermsNotAllowed(type, JsonName(f.Field)))
            .ToList();

    private static string JsonName(string propertyName) =>
        char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
}

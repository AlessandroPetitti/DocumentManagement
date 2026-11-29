using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>Sales order.</summary>
public sealed class SalesOrder : Document
{
    internal SalesOrder(Guid id, string number, Guid? sourceDocumentId, string userId, DateTimeOffset now)
        : base(id, number, sourceDocumentId, userId, now)
    {
    }

    private SalesOrder(DocumentState state, SalesOrderTerms terms) : base(state)
    {
        ExpectedDeliveryDate = terms.ExpectedDeliveryDate;
        ShippingAddress = terms.ShippingAddress;
    }

    public static SalesOrder Restore(DocumentState state, SalesOrderTerms terms) => new(state, terms);

    public override DocumentType Type => DocumentType.SalesOrder;

    public DateOnly? ExpectedDeliveryDate { get; private set; }

    /// <summary>Shipping address; when missing, the customer's address is used.</summary>
    public string? ShippingAddress { get; private set; }

    public override DocumentTerms Terms => new SalesOrderTerms(ExpectedDeliveryDate, ShippingAddress);

    protected override bool HasCompleteTerms => ExpectedDeliveryDate.HasValue;

    protected override Result ApplyTerms(DocumentTerms terms)
    {
        if (terms is not SalesOrderTerms salesOrderTerms)
        {
            return DocumentErrors.TermsTypeMismatch(Type);
        }

        ExpectedDeliveryDate = salesOrderTerms.ExpectedDeliveryDate;
        ShippingAddress = string.IsNullOrWhiteSpace(salesOrderTerms.ShippingAddress) ? null : salesOrderTerms.ShippingAddress.Trim();
        return Result.Success();
    }
}

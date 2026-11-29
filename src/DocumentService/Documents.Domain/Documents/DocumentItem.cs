using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>Value object: document line item (product or service).</summary>
public sealed record DocumentItem
{
    private DocumentItem(
        string? productCode, string description, decimal quantity, decimal unitPrice, decimal discountPercent, decimal vatRate)
    {
        ProductCode = productCode;
        Description = description;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        VatRate = vatRate;

        NetAmount = Money.Round(quantity * unitPrice * (1 - discountPercent / 100m));
        TaxAmount = Money.Round(NetAmount * vatRate / 100m);
    }

    public string? ProductCode { get; }
    public string Description { get; }
    public decimal Quantity { get; }
    public decimal UnitPrice { get; }
    public decimal DiscountPercent { get; }
    public decimal VatRate { get; }

    public decimal NetAmount { get; }
    public decimal TaxAmount { get; }
    public decimal GrossAmount => NetAmount + TaxAmount;

    public static Result<DocumentItem> Create(
        string? productCode, string? description, decimal quantity, decimal unitPrice, decimal discountPercent, decimal vatRate)
    {
        var errors = new List<Error>();

        if (string.IsNullOrWhiteSpace(description)) errors.Add(DocumentErrors.ItemDescriptionRequired);
        if (quantity <= 0) errors.Add(DocumentErrors.ItemInvalidQuantity);
        if (unitPrice < 0) errors.Add(DocumentErrors.ItemInvalidUnitPrice);
        if (discountPercent is < 0 or > 100 || vatRate is < 0 or > 100) errors.Add(DocumentErrors.ItemInvalidPercentage);

        if (errors.Count > 0)
        {
            return Result.Failure<DocumentItem>(errors);
        }

        return new DocumentItem(
            string.IsNullOrWhiteSpace(productCode) ? null : productCode.Trim(),
            description!.Trim(), quantity, unitPrice, discountPercent, vatRate);
    }
}

/// <summary>Value object: document totals, always derived from the line items.</summary>
public sealed record DocumentTotals(decimal Net, decimal Tax, decimal Gross)
{
    public static DocumentTotals From(IEnumerable<DocumentItem> items)
    {
        decimal net = 0, tax = 0;
        foreach (var item in items)
        {
            net += item.NetAmount;
            tax += item.TaxAmount;
        }

        return new DocumentTotals(net, tax, net + tax);
    }
}

internal static class Money
{
    /// <summary>Commercial rounding to 2 decimal places.</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}

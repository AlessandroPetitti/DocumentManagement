using Documents.Domain.Documents;

namespace Documents.Domain.Tests;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("", 1, 10, 0, 22, "Item.DescriptionRequired")]
    [InlineData("License", 0, 10, 0, 22, "Item.InvalidQuantity")]
    [InlineData("License", 1, -1, 0, 22, "Item.InvalidUnitPrice")]
    [InlineData("License", 1, 10, 120, 22, "Item.InvalidPercentage")]
    [InlineData("License", 1, 10, 0, -4, "Item.InvalidPercentage")]
    public void DocumentItem_WithInvalidData_Fails(
        string description, decimal quantity, decimal unitPrice, decimal discount, decimal vat, string expectedCode)
    {
        var result = DocumentItem.Create(null, description, quantity, unitPrice, discount, vat);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, e => e.Code == expectedCode);
    }

    [Fact]
    public void DocumentItem_RoundsAmountsToTwoDecimals()
    {
        // 3 x 0.335 = 1.005 → 1.01 (commercial rounding); 22% VAT = 0.2222 → 0.22
        var item = DocumentItem.Create(null, "Service", 3, 0.335m, 0, 22).Value;

        Assert.Equal(1.01m, item.NetAmount);
        Assert.Equal(0.22m, item.TaxAmount);
        Assert.Equal(1.23m, item.GrossAmount);
    }

    [Fact]
    public void CustomerInfo_WithoutName_Fails()
    {
        var result = CustomerInfo.Create("C1", "  ", "IT123", null, null);

        Assert.Equal(DocumentErrors.CustomerNameRequired, result.Error);
    }

    [Fact]
    public void CustomerInfo_NormalizesBlankValues()
    {
        var customer = CustomerInfo.Create("  ", " Acme Ltd ", "", null, " 1 Main Street ").Value;

        Assert.Null(customer.CustomerId);
        Assert.Equal("Acme Ltd", customer.Name);
        Assert.Null(customer.VatNumber);
        Assert.Equal("1 Main Street", customer.Address);
        Assert.False(customer.IsComplete);
    }
}

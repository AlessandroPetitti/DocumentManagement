using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>
/// Value object: snapshot of the customer's commercial data at the time the document
/// is drawn up (embedded). Later changes to the customer master data do not
/// retroactively alter the document.
/// </summary>
public sealed record CustomerInfo
{
    private CustomerInfo(string? customerId, string name, string? vatNumber, string? email, string? address)
    {
        CustomerId = customerId;
        Name = name;
        VatNumber = vatNumber;
        Email = email;
        Address = address;
    }

    /// <summary>Reference to the Customer Service master data (if any).</summary>
    public string? CustomerId { get; }
    public string Name { get; }
    public string? VatNumber { get; }
    public string? Email { get; }
    public string? Address { get; }

    /// <summary>Minimum tax data required for the document to be considered complete.</summary>
    public bool IsComplete => VatNumber is not null && Address is not null;

    public static Result<CustomerInfo> Create(
        string? customerId, string? name, string? vatNumber, string? email, string? address)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return DocumentErrors.CustomerNameRequired;
        }

        return new CustomerInfo(Normalize(customerId), name.Trim(), Normalize(vatNumber), Normalize(email), Normalize(address));
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

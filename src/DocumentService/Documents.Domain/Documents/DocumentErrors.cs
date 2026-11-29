using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>Catalog of document-related domain errors.</summary>
public static class DocumentErrors
{
    public static Error NotEditable(DocumentStatus status) => Error.BusinessRule(
        "Document.NotEditable",
        $"A document in status '{status}' cannot be modified.");

    public static Error InvalidStatusTransition(DocumentStatus from, DocumentStatus to) => Error.BusinessRule(
        "Document.InvalidStatusTransition",
        $"Status transition from '{from}' to '{to}' is not allowed.");

    public static Error SourceNotApproved(DocumentStatus status) => Error.BusinessRule(
        "Document.SourceNotApproved",
        $"Only an approved document can generate derived documents (current status: '{status}').");

    public static Error DerivationNotAllowed(DocumentType source, DocumentType target) => Error.BusinessRule(
        "Document.DerivationNotAllowed",
        $"A '{target}' document cannot be generated from a '{source}' document.");

    public static Error TermsTypeMismatch(DocumentType type) => Error.Validation(
        "Document.TermsTypeMismatch",
        $"The provided terms are not compatible with a '{type}' document.");

    public static Error TermsNotAllowed(DocumentType type, string field) => Error.Validation(
        "Document.TermsNotAllowed",
        $"The field '{field}' is not allowed for '{type}' documents.");

    public static readonly Error InvalidCurrency = Error.Validation(
        "Document.InvalidCurrency",
        "The currency must be a 3-letter uppercase ISO 4217 code (e.g. EUR).");

    public static readonly Error CustomerNameRequired = Error.Validation(
        "Customer.NameRequired",
        "The customer name is required.");

    public static readonly Error ItemDescriptionRequired = Error.Validation(
        "Item.DescriptionRequired",
        "The item description is required.");

    public static readonly Error ItemInvalidQuantity = Error.Validation(
        "Item.InvalidQuantity",
        "The quantity must be greater than zero.");

    public static readonly Error ItemInvalidUnitPrice = Error.Validation(
        "Item.InvalidUnitPrice",
        "The unit price cannot be negative.");

    public static readonly Error ItemInvalidPercentage = Error.Validation(
        "Item.InvalidPercentage",
        "Discount and VAT rate must be between 0 and 100.");
}

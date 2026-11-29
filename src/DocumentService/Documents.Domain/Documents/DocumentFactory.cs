using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>
/// Factory: single creation point for documents, both new ones and those derived from an existing document.
/// Centralizes status initialization and derivation rules.
/// </summary>
public static class DocumentFactory
{
    /// <summary>Allowed commercial flow: Quote → Proforma → Sales order.</summary>
    private static readonly IReadOnlyDictionary<DocumentType, DocumentType[]> AllowedDerivations =
        new Dictionary<DocumentType, DocumentType[]>
        {
            [DocumentType.Quote] = [DocumentType.Proforma, DocumentType.SalesOrder],
            [DocumentType.Proforma] = [DocumentType.SalesOrder],
            [DocumentType.SalesOrder] = []
        };

    public static bool CanDerive(DocumentType source, DocumentType target) =>
        AllowedDerivations.TryGetValue(source, out var targets) && targets.Contains(target);

    /// <summary>Empty terms for the given type (the document is created in Incomplete status).</summary>
    public static DocumentTerms EmptyTermsFor(DocumentType type) => type switch
    {
        DocumentType.Quote => new QuoteTerms(null),
        DocumentType.Proforma => new ProformaTerms(null, null),
        DocumentType.SalesOrder => new SalesOrderTerms(null, null),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported document type.")
    };

    public static Result<Document> Create(
        DocumentType type, Guid id, string number, DocumentContent content, string userId, DateTimeOffset now) =>
        Create(type, id, number, content, sourceDocumentId: null, userId, now);

    /// <summary>
    /// Generates a new document from an existing one, copying the commercial data
    /// (customer, currency, line items) to preserve a snapshot taken at derivation time.
    /// </summary>
    public static Result<Document> CreateFrom(
        Document source, DocumentType targetType, Guid id, string number, DocumentTerms? terms, string userId, DateTimeOffset now)
    {
        var check = EnsureCanDerive(source, targetType);
        if (check.IsFailure)
        {
            return Result.Failure<Document>(check.Errors);
        }

        var content = new DocumentContent(source.Customer, source.Currency, source.Items, terms ?? EmptyTermsFor(targetType));
        return Create(targetType, id, number, content, source.Id, userId, now);
    }

    /// <summary>Derivation rules: allowed flow and approved source.</summary>
    public static Result EnsureCanDerive(Document source, DocumentType targetType)
    {
        if (!CanDerive(source.Type, targetType))
        {
            return DocumentErrors.DerivationNotAllowed(source.Type, targetType);
        }

        if (source.Status != DocumentStatus.Approved)
        {
            return DocumentErrors.SourceNotApproved(source.Status);
        }

        return Result.Success();
    }

    private static Result<Document> Create(
        DocumentType type, Guid id, string number, DocumentContent content, Guid? sourceDocumentId, string userId, DateTimeOffset now)
    {
        Document document = type switch
        {
            DocumentType.Quote => new Quote(id, number, sourceDocumentId, userId, now),
            DocumentType.Proforma => new Proforma(id, number, sourceDocumentId, userId, now),
            DocumentType.SalesOrder => new SalesOrder(id, number, sourceDocumentId, userId, now),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported document type.")
        };

        var initialization = document.InitializeContent(content, userId, now);
        return initialization.IsSuccess ? document : Result.Failure<Document>(initialization.Errors);
    }
}

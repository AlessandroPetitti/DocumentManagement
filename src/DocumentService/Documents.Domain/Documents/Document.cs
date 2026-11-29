using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>
/// Editable commercial content of a document.
/// </summary>
public sealed record DocumentContent(
    CustomerInfo Customer,
    string Currency,
    IReadOnlyList<DocumentItem> Items,
    DocumentTerms Terms);

/// <summary>
/// Persisted state of a document, used exclusively to rebuild the aggregate
/// from the data store (memento).
/// </summary>
public sealed record DocumentState(
    Guid Id,
    string Number,
    DocumentStatus Status,
    CustomerInfo Customer,
    string Currency,
    IReadOnlyList<DocumentItem> Items,
    Guid? SourceDocumentId,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset UpdatedAt,
    string UpdatedBy);

/// <summary>
/// Aggregate root: holds the data and behavior shared by every document type
/// (editing, totals calculation, completeness, status transitions).
/// Subclasses add the terms specific to their type.
/// </summary>
public abstract class Document
{
    private readonly List<DocumentItem> _items = [];

    /// <summary>Constructor for a new document: the content is set by the factory.</summary>
    private protected Document(Guid id, string number, Guid? sourceDocumentId, string userId, DateTimeOffset now)
    {
        Id = id;
        Number = number;
        SourceDocumentId = sourceDocumentId;
        Status = DocumentStatus.Incomplete;
        Customer = null!; // set by InitializeContent, which the factory always calls
        Currency = string.Empty;
        Totals = DocumentTotals.From([]);
        CreatedAt = UpdatedAt = now;
        CreatedBy = UpdatedBy = userId;
    }

    /// <summary>Constructor used to rebuild the aggregate from the data store.</summary>
    private protected Document(DocumentState state)
    {
        Id = state.Id;
        Number = state.Number;
        Status = state.Status;
        Customer = state.Customer;
        Currency = state.Currency;
        _items.AddRange(state.Items);
        Totals = DocumentTotals.From(_items);
        SourceDocumentId = state.SourceDocumentId;
        CreatedAt = state.CreatedAt;
        CreatedBy = state.CreatedBy;
        UpdatedAt = state.UpdatedAt;
        UpdatedBy = state.UpdatedBy;
    }

    public Guid Id { get; }
    public string Number { get; }
    public abstract DocumentType Type { get; }
    public DocumentStatus Status { get; private set; }
    public CustomerInfo Customer { get; private set; }
    public string Currency { get; private set; }
    public IReadOnlyList<DocumentItem> Items => _items.AsReadOnly();
    public DocumentTotals Totals { get; private set; }

    /// <summary>Source document, set for derived documents.</summary>
    public Guid? SourceDocumentId { get; }

    public DateTimeOffset CreatedAt { get; }
    public string CreatedBy { get; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public string UpdatedBy { get; private set; }

    /// <summary>Terms specific to the document type.</summary>
    public abstract DocumentTerms Terms { get; }

    public bool IsEditable => Status is DocumentStatus.Incomplete or DocumentStatus.Complete;

    /// <summary>The document contains all mandatory information.</summary>
    public bool IsComplete => Customer.IsComplete && _items.Count > 0 && HasCompleteTerms;

    protected abstract bool HasCompleteTerms { get; }

    /// <summary>Changes the document content. Allowed only in Incomplete or Complete status.</summary>
    public Result Update(DocumentContent content, string userId, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return DocumentErrors.NotEditable(Status);
        }

        return ApplyContent(content, userId, now);
    }

    public Result Send(string userId, DateTimeOffset now) =>
        TransitionTo(DocumentStatus.Sent, requiredStatus: DocumentStatus.Complete, userId, now);

    public Result Approve(string userId, DateTimeOffset now) =>
        TransitionTo(DocumentStatus.Approved, requiredStatus: DocumentStatus.Sent, userId, now);

    // Extension point – rejection, not implemented in this conceptual version:
    // public Result Reject(string userId, DateTimeOffset now) =>
    //     TransitionTo(DocumentStatus.Rejected, requiredStatus: DocumentStatus.Sent, userId, now);
    // It would be exposed as POST /api/v1/documents/{id}/reject with the "documents:approve" policy,
    // through a Reject value in DocumentStatusAction, exactly like Approve.

    internal Result InitializeContent(DocumentContent content, string userId, DateTimeOffset now) =>
        ApplyContent(content, userId, now);

    /// <summary>Applies the terms, after checking that they belong to this document type.</summary>
    protected abstract Result ApplyTerms(DocumentTerms terms);

    private Result ApplyContent(DocumentContent content, string userId, DateTimeOffset now)
    {
        if (!IsValidCurrency(content.Currency))
        {
            return DocumentErrors.InvalidCurrency;
        }

        var terms = ApplyTerms(content.Terms);
        if (terms.IsFailure)
        {
            return terms;
        }

        Customer = content.Customer;
        Currency = content.Currency;
        _items.Clear();
        _items.AddRange(content.Items);
        Totals = DocumentTotals.From(_items);

        Status = IsComplete ? DocumentStatus.Complete : DocumentStatus.Incomplete;
        Touch(userId, now);
        return Result.Success();
    }

    private Result TransitionTo(DocumentStatus target, DocumentStatus requiredStatus, string userId, DateTimeOffset now)
    {
        if (Status != requiredStatus)
        {
            return DocumentErrors.InvalidStatusTransition(Status, target);
        }

        Status = target;
        Touch(userId, now);
        return Result.Success();
    }

    private static bool IsValidCurrency(string currency) =>
        currency is { Length: 3 } && currency.All(char.IsAsciiLetterUpper);

    private void Touch(string userId, DateTimeOffset now)
    {
        UpdatedAt = now;
        UpdatedBy = userId;
    }
}

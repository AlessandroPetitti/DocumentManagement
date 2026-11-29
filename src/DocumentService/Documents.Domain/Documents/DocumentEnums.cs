namespace Documents.Domain.Documents;

public enum DocumentType
{
    Quote,
    Proforma,
    SalesOrder
}

/// <summary>
/// Document statuses. Allowed transitions:
/// <c>Incomplete ↔ Complete → Sent → Approved | Rejected</c>.
/// The Incomplete ↔ Complete transition is automatic and depends on whether all
/// mandatory information is present; Send and Approve are explicit actions.
/// Rejected is part of the model but no action leads to it yet.
/// </summary>
public enum DocumentStatus
{
    Incomplete,
    Complete,
    Sent,
    Approved,
    Rejected
}

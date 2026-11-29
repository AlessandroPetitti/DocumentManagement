using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>Proforma invoice.</summary>
public sealed class Proforma : Document
{
    internal Proforma(Guid id, string number, Guid? sourceDocumentId, string userId, DateTimeOffset now)
        : base(id, number, sourceDocumentId, userId, now)
    {
    }

    private Proforma(DocumentState state, ProformaTerms terms) : base(state)
    {
        PaymentTerms = terms.PaymentTerms;
        PaymentDueDate = terms.PaymentDueDate;
    }

    public static Proforma Restore(DocumentState state, ProformaTerms terms) => new(state, terms);

    public override DocumentType Type => DocumentType.Proforma;

    /// <summary>Payment terms (e.g. "Bank transfer, 30 days from invoice date").</summary>
    public string? PaymentTerms { get; private set; }

    public DateOnly? PaymentDueDate { get; private set; }

    public override DocumentTerms Terms => new ProformaTerms(PaymentTerms, PaymentDueDate);

    protected override bool HasCompleteTerms => !string.IsNullOrWhiteSpace(PaymentTerms) && PaymentDueDate.HasValue;

    protected override Result ApplyTerms(DocumentTerms terms)
    {
        if (terms is not ProformaTerms proformaTerms)
        {
            return DocumentErrors.TermsTypeMismatch(Type);
        }

        PaymentTerms = string.IsNullOrWhiteSpace(proformaTerms.PaymentTerms) ? null : proformaTerms.PaymentTerms.Trim();
        PaymentDueDate = proformaTerms.PaymentDueDate;
        return Result.Success();
    }
}

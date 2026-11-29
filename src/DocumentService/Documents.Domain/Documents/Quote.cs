using Documents.Domain.Common;

namespace Documents.Domain.Documents;

/// <summary>Quote.</summary>
public sealed class Quote : Document
{
    internal Quote(Guid id, string number, Guid? sourceDocumentId, string userId, DateTimeOffset now)
        : base(id, number, sourceDocumentId, userId, now)
    {
    }

    private Quote(DocumentState state, QuoteTerms terms) : base(state) => ValidUntil = terms.ValidUntil;

    public static Quote Restore(DocumentState state, QuoteTerms terms) => new(state, terms);

    public override DocumentType Type => DocumentType.Quote;

    /// <summary>Date until which the offer is valid.</summary>
    public DateOnly? ValidUntil { get; private set; }

    public override DocumentTerms Terms => new QuoteTerms(ValidUntil);

    protected override bool HasCompleteTerms => ValidUntil.HasValue;

    protected override Result ApplyTerms(DocumentTerms terms)
    {
        if (terms is not QuoteTerms quoteTerms)
        {
            return DocumentErrors.TermsTypeMismatch(Type);
        }

        ValidUntil = quoteTerms.ValidUntil;
        return Result.Success();
    }
}

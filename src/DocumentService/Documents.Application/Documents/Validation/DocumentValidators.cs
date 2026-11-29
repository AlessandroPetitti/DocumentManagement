using Documents.Application.Documents.Commands;
using Documents.Application.Documents.Dtos;
using Documents.Application.Documents.Queries;
using FluentValidation;

namespace Documents.Application.Documents.Validation;

/// <summary>
/// Formal input validation (presence, formats, lengths). Business invariants
/// remain the responsibility of the domain.
/// </summary>
internal sealed class CustomerDtoValidator : AbstractValidator<CustomerDto>
{
    public CustomerDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CustomerId).MaximumLength(64);
        RuleFor(x => x.VatNumber).MaximumLength(32);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(500);
    }
}

internal sealed class DocumentItemInputValidator : AbstractValidator<DocumentItemInput>
{
    public DocumentItemInputValidator()
    {
        RuleFor(x => x.ProductCode).MaximumLength(64);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.VatRate).InclusiveBetween(0, 100);
    }
}

internal sealed class DocumentTermsDtoValidator : AbstractValidator<DocumentTermsDto>
{
    public DocumentTermsDtoValidator()
    {
        RuleFor(x => x.PaymentTerms).MaximumLength(500);
        RuleFor(x => x.ShippingAddress).MaximumLength(500);
    }
}

/// <summary>Rules shared by the create and update content.</summary>
internal sealed class DocumentContentInputValidator : AbstractValidator<IDocumentContentInput>
{
    public const int MaxItems = 500;

    public DocumentContentInputValidator()
    {
        RuleFor(x => x.Customer).NotNull().SetValidator(new CustomerDtoValidator());
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Matches("^[A-Za-z]{3}$").WithMessage("The currency must be a 3-letter ISO 4217 code (e.g. EUR).");
        RuleFor(x => x.Items)
            .NotNull()
            .Must(items => items is null || items.Count <= MaxItems)
            .WithMessage($"A document can contain at most {MaxItems} line items.");
        RuleForEach(x => x.Items).NotNull().SetValidator(new DocumentItemInputValidator());
        RuleFor(x => x.Terms).SetValidator(new DocumentTermsDtoValidator()!).When(x => x.Terms is not null);
    }
}

internal sealed class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        Include(new DocumentContentInputValidator());
    }
}

internal sealed class UpdateDocumentCommandValidator : AbstractValidator<UpdateDocumentCommand>
{
    public UpdateDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        Include(new DocumentContentInputValidator());
    }
}

internal sealed class GenerateDocumentCommandValidator : AbstractValidator<GenerateDocumentCommand>
{
    public GenerateDocumentCommandValidator()
    {
        RuleFor(x => x.SourceDocumentId).NotEmpty();
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.Terms).SetValidator(new DocumentTermsDtoValidator()!).When(x => x.Terms is not null);
    }
}

internal sealed class SearchDocumentsQueryValidator : AbstractValidator<SearchDocumentsQuery>
{
    public SearchDocumentsQueryValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CustomerName).MaximumLength(200);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, SearchDocumentsQuery.MaxPageSize);
    }
}

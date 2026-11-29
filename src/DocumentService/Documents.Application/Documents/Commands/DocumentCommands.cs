using Documents.Application.Abstractions;
using Documents.Application.Documents.Dtos;
using Documents.Domain.Documents;

namespace Documents.Application.Documents.Commands;

/// <summary>Commercial content shared by the create and update commands.</summary>
public interface IDocumentContentInput
{
    CustomerDto Customer { get; }
    string Currency { get; }
    IReadOnlyList<DocumentItemInput> Items { get; }
    DocumentTermsDto? Terms { get; }
}

public sealed record CreateDocumentCommand(
    DocumentType Type,
    CustomerDto Customer,
    string Currency,
    IReadOnlyList<DocumentItemInput> Items,
    DocumentTermsDto? Terms) : ICommand<DocumentDto>, IDocumentContentInput;

/// <summary>Replaces the content of an existing document.</summary>
public sealed record UpdateDocumentCommand(
    Guid DocumentId,
    CustomerDto Customer,
    string Currency,
    IReadOnlyList<DocumentItemInput> Items,
    DocumentTermsDto? Terms) : ICommand<DocumentDto>, IDocumentContentInput;

/// <summary>Generates a document of type <paramref name="TargetType"/> from an existing document.</summary>
public sealed record GenerateDocumentCommand(
    Guid SourceDocumentId,
    DocumentType TargetType,
    DocumentTermsDto? Terms) : ICommand<DocumentDto>;

public enum DocumentStatusAction
{
    Send,
    Approve
}

public sealed record ChangeDocumentStatusCommand(
    Guid DocumentId,
    DocumentStatusAction Action) : ICommand<DocumentDto>;

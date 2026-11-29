using Documents.Domain.Common;

namespace Documents.Application.Documents;

/// <summary>Application-level (non-domain) errors for the document use cases.</summary>
public static class ApplicationErrors
{
    public static Error DocumentNotFound(Guid id) => Error.NotFound(
        "Document.NotFound",
        $"Document '{id}' was not found.");
}

namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipePlaceholderValueContent(
    string PlaceholderId,
    string? Content,
    string? Sha256);

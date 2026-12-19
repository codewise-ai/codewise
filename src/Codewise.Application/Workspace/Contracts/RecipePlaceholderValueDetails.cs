namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipePlaceholderValueDetails(
    string Id,
    string? Content,
    string? Sha256);

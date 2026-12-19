namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipePlaceholderValueUpdateRequest(
    string? Id,
    string? Sha256);

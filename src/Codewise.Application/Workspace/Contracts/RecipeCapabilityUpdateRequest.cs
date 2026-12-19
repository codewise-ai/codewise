namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeCapabilityUpdateRequest(
    string? Module,
    string? Action,
    string? Id,
    string? Name,
    string? CapabilityTypeId,
    IReadOnlyList<RecipeComponentUpdateRequest>? Components);

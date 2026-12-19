namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeComponentUpdateRequest(
    string? Action,
    string? ComponentId,
    string? Name,
    string? BoundaryId,
    string? SlotId = null,
    string? LayerId = null,
    string? ComponentTypeId = null,
    IReadOnlyList<RecipePlaceholderValueUpdateRequest>? PlaceholderValues = null);

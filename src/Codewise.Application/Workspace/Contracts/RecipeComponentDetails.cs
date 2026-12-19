namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeComponentDetails(
    string Action,
    string ComponentId,
    string Name,
    string BoundaryId,
    string? SlotId,
    string? LayerId,
    string? ComponentTypeId,
    IReadOnlyList<RecipePlaceholderValueDetails> PlaceholderValues);

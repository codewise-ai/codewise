namespace Codewise.Application.Workspace.Contracts;

/// <summary>Update payload of a recipe plan. Omitted placeholderValues preserve stored references.</summary>
public sealed record RecipeUpdateRequest(
    string? Name = null,
    string? State = null,
    IReadOnlyList<RecipeCapabilityUpdateRequest>? Capabilities = null);

namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeCapabilityDetails(
    string Module,
    string Action,
    string Id,
    string Name,
    string CapabilityTypeId,
    IReadOnlyList<RecipeComponentDetails> Components);

namespace Codewise.Application.Workspace.Contracts;

/// <summary>Full reading of one recipe plan, including stored placeholder values.</summary>
public sealed record RecipeDetails(
    string Id,
    string Name,
    string State,
    string SpecificationKey,
    IReadOnlyList<RecipeCapabilityDetails> Capabilities);

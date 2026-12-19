namespace Codewise.Application.Workspace.Contracts;

/// <summary>List row of one workspace-level recipe (change plan).</summary>
public sealed record RecipeSummary(
    string Id,
    string Name,
    string State,
    int CapabilityCount,
    int ComponentCount,
    IReadOnlyList<string> Modules);

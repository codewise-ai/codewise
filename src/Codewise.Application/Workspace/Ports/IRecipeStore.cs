namespace Codewise.Application.Workspace.Ports;

/// <summary>
/// Persistence for workspace-level recipes (change plans). The adapter owns the recipe
/// folder layout and JSON documents; placeholder values live in the shared placeholder store.
/// </summary>
public interface IRecipeStore
{
    IReadOnlyList<Recipe> List(string? query = null);

    Recipe? Find(string recipeId);

    void Save(Recipe recipe);
}

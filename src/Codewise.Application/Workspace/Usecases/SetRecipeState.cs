namespace Codewise.Application.Workspace.Usecases;

public sealed record SetRecipeStateRequest(string RecipeId, string State);

public sealed class SetRecipeState(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder)
{
    public RecipeDetails Execute(SetRecipeStateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var recipe = recipes.Find(request.RecipeId)
            ?? throw new KeyNotFoundException($"Recipe '{request.RecipeId}' was not found.");
        var updated = recipe.WithState(RecipeWire.ParseState(request.State));
        recipes.Save(updated);
        return RecipeMapper.ToDetails(updated, modules, values, format, binder);
    }
}

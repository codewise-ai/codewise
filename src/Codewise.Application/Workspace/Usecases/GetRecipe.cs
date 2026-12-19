namespace Codewise.Application.Workspace.Usecases;

public sealed record GetRecipeRequest(string RecipeId);

public sealed class GetRecipe(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder)
{
    public RecipeDetails Execute(GetRecipeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var recipe = recipes.Find(request.RecipeId)
            ?? throw new KeyNotFoundException($"Recipe '{request.RecipeId}' was not found.");
        return RecipeMapper.ToDetails(recipe, modules, values, format, binder);
    }
}

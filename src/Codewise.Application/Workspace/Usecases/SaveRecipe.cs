namespace Codewise.Application.Workspace.Usecases;

public sealed record SaveRecipeRequest(string RecipeId, RecipeUpdateRequest Update);

public sealed class SaveRecipe(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder)
{
    public RecipeDetails Execute(SaveRecipeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Update);
        var existing = recipes.Find(request.RecipeId);
        var recipe = RecipeMapper.Build(request.RecipeId, request.Update, existing);
        recipes.Save(recipe);
        return RecipeMapper.ToDetails(recipe, modules, values, format, binder);
    }
}

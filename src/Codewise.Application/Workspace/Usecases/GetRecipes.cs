namespace Codewise.Application.Workspace.Usecases;

public sealed record GetRecipesRequest(string? Query = null);

public sealed class GetRecipes(IRecipeStore recipes)
{
    public IReadOnlyList<RecipeSummary> Execute(GetRecipesRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return recipes.List(request.Query)
            .Select(RecipeMapper.ToSummary)
            .OrderBy(summary => summary.Name, StringComparer.Ordinal)
            .ThenBy(summary => summary.Id, StringComparer.Ordinal)
            .ToArray();
    }
}

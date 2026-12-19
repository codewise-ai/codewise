using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a workspace-level recipe and its unified specification key.</summary>
public sealed record RecipeKey
{
    private RecipeKey(string recipeId) =>
        RecipeId = IdentifierSegment.Create(recipeId, nameof(recipeId)).Value;

    public string RecipeId { get; }

    public static RecipeKey Create(string recipeId) => new(recipeId);

    public string ToStorageKey() => $"@RECIPES/{RecipeId}";
}

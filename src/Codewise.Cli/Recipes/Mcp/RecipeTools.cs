using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Recipes.Mcp;

/// <summary>
/// Workspace-level MCP access to recipes (change plans): list/read/save the plan, check it
/// against the current model, change state, and read or write stored placeholder values.
/// The Markdown specification is read and written through the shared specification resource
/// and <c>write_specification</c> tool using the recipe key <c>@RECIPES/{recipeId}</c>.
/// </summary>
[McpServerToolType]
public sealed class RecipeTools
{
    [McpServerTool, Description(
        "Lists workspace-level recipes (change plans), optionally filtered by a free-text query. "
        + "Each item reports its id, state, affected modules and capability/component counts.")]
    public static IReadOnlyList<RecipeSummary> ListRecipes(
        GetRecipes useCase,
        [Description("Optional free-text query over id, capabilities, components and modules.")]
        string? query = null) =>
        useCase.Execute(new GetRecipesRequest(query));

    [McpServerTool, Description(
        "Reads one workspace-level recipe plan: state, capabilities, components and their stored "
        + "placeholder values. Its Markdown specification is addressed by the returned specificationKey.")]
    public static RecipeDetails GetRecipe(
        [Description("Recipe identifier.")] string recipeId,
        GetRecipe useCase) =>
        useCase.Execute(new GetRecipeRequest(recipeId));

    [McpServerTool, Description(
        "Creates or updates a workspace-level recipe plan. The id comes from the recipe path; "
        + "state is pending, in-progress or done. Placeholder values omitted from a component keep "
        + "their existing stored references. The plan never stores source content.")]
    public static RecipeDetails SaveRecipe(
        [Description("Recipe identifier.")] string recipeId,
        [Description("The recipe plan document: state and capabilities.")]
        RecipeUpdateRequest update,
        SaveRecipe useCase) =>
        useCase.Execute(new SaveRecipeRequest(recipeId, update));

    [McpServerTool, Description(
        "Read-only validation of a recipe against the current workspace model. Reports issues "
        + "and planned target status; writes nothing.")]
    public static RecipeCheckResult CheckRecipe(
        [Description("Recipe identifier.")] string recipeId,
        CheckRecipe useCase) =>
        useCase.Execute(new CheckRecipeRequest(recipeId));

    [McpServerTool, Description(
        "Updates a recipe's state: pending, in-progress or done.")]
    public static RecipeDetails SetRecipeState(
        [Description("Recipe identifier.")] string recipeId,
        [Description("New state: pending, in-progress or done.")] string state,
        SetRecipeState useCase) =>
        useCase.Execute(new SetRecipeStateRequest(recipeId, state));

    [McpServerTool, Description(
        "Reads one stored placeholder value of a recipe component.")]
    public static RecipePlaceholderValueContent? GetRecipePlaceholderValue(
        [Description("Recipe identifier.")] string recipeId,
        [Description("Module identifier.")] string module,
        [Description("Capability type identifier.")] string capabilityTypeId,
        [Description("Capability identifier.")] string capabilityId,
        [Description("Component identifier.")] string componentId,
        [Description("Placeholder identifier.")] string placeholderId,
        GetRecipePlaceholderValue useCase) =>
        useCase.Execute(new GetRecipePlaceholderValueRequest(
            recipeId, module, capabilityTypeId, capabilityId, componentId, placeholderId));

    [McpServerTool, Description(
        "Writes one stored placeholder value of a recipe component with the same JSON shape and "
        + "SHA-256 concurrency rule as component and slot values. Omit expectedSha256 to create.")]
    public static RecipePlaceholderValueContent SetRecipePlaceholderValue(
        [Description("Recipe identifier.")] string recipeId,
        [Description("Module identifier.")] string module,
        [Description("Capability type identifier.")] string capabilityTypeId,
        [Description("Capability identifier.")] string capabilityId,
        [Description("Component identifier.")] string componentId,
        [Description("Placeholder identifier.")] string placeholderId,
        [Description("JSON content of the placeholder value.")] string content,
        SetRecipePlaceholderValue useCase,
        [Description("Current sha256; omit to create.")] string? expectedSha256 = null) =>
        useCase.Execute(new SetRecipePlaceholderValueRequest(
            recipeId,
            module,
            capabilityTypeId,
            capabilityId,
            componentId,
            placeholderId,
            new SpecificationUpdate(content, expectedSha256)));
}

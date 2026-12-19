using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Recipes.Api;

public sealed record RecipeStateUpdate(string State);

public static class RecipeEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet(
            "/api/recipes",
            (string? q, GetRecipes useCase) =>
                useCase.Execute(new GetRecipesRequest(q)));

        api.MapGet(
            "/api/recipes/{recipeId}",
            (string recipeId, GetRecipe useCase) =>
                useCase.Execute(new GetRecipeRequest(recipeId)));

        api.MapPut(
            "/api/recipes/{recipeId}",
            (string recipeId, RecipeUpdateRequest update, SaveRecipe useCase) =>
                useCase.Execute(new SaveRecipeRequest(recipeId, update)));

        api.MapPut(
            "/api/recipes/{recipeId}/state",
            (string recipeId, RecipeStateUpdate update, SetRecipeState useCase) =>
                useCase.Execute(new SetRecipeStateRequest(recipeId, update.State)));

        api.MapPost(
            "/api/recipes/{recipeId}/check",
            (string recipeId, CheckRecipe useCase) =>
                useCase.Execute(new CheckRecipeRequest(recipeId)));

        api.MapGet(
            "/api/recipes/{recipeId}/capabilities/{module}/{capabilityTypeId}/{capabilityId}/components/{componentId}/placeholder-values/{placeholderId}",
            (
                string recipeId,
                string module,
                string capabilityTypeId,
                string capabilityId,
                string componentId,
                string placeholderId,
                GetRecipePlaceholderValue useCase) =>
                useCase.Execute(new GetRecipePlaceholderValueRequest(
                    recipeId, module, capabilityTypeId, capabilityId, componentId, placeholderId)));

        api.MapPut(
            "/api/recipes/{recipeId}/capabilities/{module}/{capabilityTypeId}/{capabilityId}/components/{componentId}/placeholder-values/{placeholderId}",
            (
                string recipeId,
                string module,
                string capabilityTypeId,
                string capabilityId,
                string componentId,
                string placeholderId,
                SpecificationUpdate update,
                SetRecipePlaceholderValue useCase) =>
                useCase.Execute(new SetRecipePlaceholderValueRequest(
                    recipeId,
                    module,
                    capabilityTypeId,
                    capabilityId,
                    componentId,
                    placeholderId,
                    update)));
    }
}

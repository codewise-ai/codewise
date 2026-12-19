using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.Recipes.Wiring;

/// <summary>Registers the workspace-level recipe (change plan) use cases.</summary>
internal static class RecipeUsecases
{
    public static IServiceCollection AddRecipes(this IServiceCollection services)
    {
        services.AddSingleton<GetRecipes>();
        services.AddSingleton<GetRecipe>();
        services.AddSingleton<SaveRecipe>();
        services.AddSingleton<CheckRecipe>();
        services.AddSingleton<SetRecipeState>();
        services.AddSingleton<GetRecipePlaceholderValue>();
        services.AddSingleton<SetRecipePlaceholderValue>();
        return services;
    }
}

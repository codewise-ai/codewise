using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.Shared.Wiring;

/// <summary>
/// Binds the outbound infrastructure adapters that every boundary's use cases consume:
/// project file access, specification and placeholder-value storage, hashing, formatting,
/// template validation and rendering, and the architecture repository.
/// </summary>
internal static class SharedUsecases
{
    public static IServiceCollection AddShared(this IServiceCollection services, CodewiseServiceOptions options)
    {
        services.AddSingleton<IProjectSourceFileReader>(
            _ => new FileSystemProjectSourceFileReader(options.ProjectDirectory));
        services.AddSingleton<IProjectFileReader>(
            _ => new FileSystemProjectFileReader(options.ProjectDirectory));
        services.AddSingleton<GetSpecification>();
        services.AddSingleton<SetSpecification>();
        services.AddSingleton<IModelItemSpecificationStore>(_ => new ModelItemSpecificationStore(
            options.ProjectDirectory, options.SpecificationsDirectory));
        services.AddSingleton<IComponentTypeTemplateStore>(_ => new ComponentTypeTemplateStore(
            options.ProjectDirectory, options.SpecificationsDirectory));
        services.AddSingleton<IComponentTypeSampleStore>(_ => new ComponentTypeSampleStore(
            options.ProjectDirectory, options.SpecificationsDirectory));
        services.AddSingleton<IPlaceholderValueStore>(
            _ => new PlaceholderValueStore(
                options.SpecificationsDirectory, options.DataDirectory));
        services.AddSingleton<IPlaceholderValueStoreFactory, PlaceholderValueStoreFactory>();
        services.AddSingleton<IPlaceholderValueFormat, JsonPlaceholderValueFormat>();
        services.AddSingleton<IRecipeStore>(_ => new Codewise.Infrastructure.Recipes.FileSystemRecipeStore(
            options.DataDirectory));

        services.AddSingleton(options.ModuleRepository);
        services.AddSingleton<IModuleRepository>(options.ModuleRepository);
        services.AddSingleton<IArchitectureRepository>(_ =>
            new JsonArchitectureCatalogRepository(
                JsonArchitectureCatalogStore.ModelDirectory(options.DataDirectory)));
        services.AddSingleton(options.BoundaryCatalogRepository);
        services.AddSingleton<IBoundaryCatalogRepository>(options.BoundaryCatalogRepository);

        services.AddSingleton<ITemplateValidator, ScribanTemplateValidator>();
        services.AddSingleton<IContentHash, Sha256ContentHash>();

        services.AddSingleton<PlaceholderValueBinder>();

        services.AddSingleton<IComponentTemplateRenderer>(provider => new DomainComponentTemplateRenderer(
            provider.GetRequiredService<IModuleRepository>(),
            provider.GetRequiredService<IBoundaryCatalogRepository>(),
            provider.GetRequiredService<IComponentTypeTemplateStore>(),
            provider.GetRequiredService<IProjectSourceFileReader>()));

        return services;
    }
}

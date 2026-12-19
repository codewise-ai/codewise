namespace Codewise.Application.Workspace.Usecases;

public sealed record GetRecipePlaceholderValueRequest(
    string RecipeId,
    string Module,
    string CapabilityTypeId,
    string CapabilityId,
    string ComponentId,
    string PlaceholderId);

public sealed class GetRecipePlaceholderValue(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values,
    IPlaceholderValueFormat format)
{
    public RecipePlaceholderValueContent? Execute(GetRecipePlaceholderValueRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var recipe = recipes.Find(request.RecipeId)
            ?? throw new KeyNotFoundException($"Recipe '{request.RecipeId}' was not found.");
        var capability = recipe.Capabilities.SingleOrDefault(item =>
                item.Module == request.Module
                && item.CapabilityTypeId == request.CapabilityTypeId
                && item.Id == request.CapabilityId)
            ?? throw new KeyNotFoundException(
                $"Capability '{request.Module}/{request.CapabilityTypeId}/{request.CapabilityId}' was not found in recipe '{recipe.Id}'.");
        var component = capability.Components.SingleOrDefault(item =>
                item.ComponentId == request.ComponentId)
            ?? throw new KeyNotFoundException(
                $"Component '{request.ComponentId}' was not found in recipe capability '{capability.Id}'.");
        var module = RecipeComponentResolver.FindModule(modules, capability.Module)
            ?? throw new KeyNotFoundException($"Module '{capability.Module}' was not found.");
        var capabilityType = module.CapabilityTypes.SingleOrDefault(item => item.Id == capability.CapabilityTypeId)
            ?? throw new KeyNotFoundException(
                $"Capability type '{capability.CapabilityTypeId}' was not found in module '{module.Id}'.");
        var errors = new List<string>();
        var resolution = RecipeComponentResolver.Resolve(module, capabilityType, component, errors)
            ?? throw new InvalidOperationException(string.Join("; ", errors));
        var placeholder = RecipeComponentResolver.FindPlaceholder(resolution, request.PlaceholderId)
            ?? throw new KeyNotFoundException(
                $"Placeholder '{request.PlaceholderId}' is not declared by component type '{resolution.ComponentTypeId}'.");
        var key = RecipeComponentResolver.ValueKey(recipe.Id, capability, component, placeholder.Id);
        var asset = values.Read(key, placeholder);
        if (asset is null)
        {
            return new RecipePlaceholderValueContent(placeholder.Id, null, null);
        }

        var tracked = component.PlaceholderValues.SingleOrDefault(item => item.Id == placeholder.Id);
        if (tracked is not null
            && !string.Equals(tracked.Sha256, asset.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new SpecificationAssetConflictException(placeholder.Id);
        }

        return new RecipePlaceholderValueContent(
            placeholder.Id,
            format.Format(asset.Value, placeholder),
            asset.Sha256);
    }
}

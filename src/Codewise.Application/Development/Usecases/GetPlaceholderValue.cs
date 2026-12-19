namespace Codewise.Application.Development.Usecases;

public sealed record GetPlaceholderValueRequest(PlaceholderValueKey Key);

public sealed class GetPlaceholderValue(
    IModuleRepository modules,
    IPlaceholderValueFormat format,
    IPlaceholderValueStore store)
{
    public PlaceholderValueContent? Execute(GetPlaceholderValueRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var componentKey = request.Key.ComponentKey;
        var module = modules.LoadModule(componentKey.ModuleId);
        var componentType = module.GetComponentTypeKey(
            componentKey.LayerId, componentKey.ComponentTypeId);
        var component = module.FindComponent(
            componentKey.LayerId,
            componentKey.ComponentTypeId,
            componentKey.ComponentId);
        var declared = EffectivePlaceholders(module, componentType);
        var placeholder = declared.SingleOrDefault(item => item.Id == request.Key.PlaceholderId)
            ?? throw new KeyNotFoundException(
                $"Placeholder '{request.Key.PlaceholderId}' is not declared by component type '{componentType.ComponentTypeId}'.");
        var tracked = component.PlaceholderValues.SingleOrDefault(item => item.Id == placeholder.Id);
        if (tracked is null)
        {
            return new PlaceholderValueContent(placeholder.Id, null, null);
        }

        var valueKey = PlaceholderValueKey.Create(componentKey, componentType, placeholder.Id);
        var asset = store.Read(valueKey, placeholder)
            ?? throw new SpecificationAssetNotFoundException(placeholder.Id);
        if (!string.Equals(asset.Sha256, tracked.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new SpecificationAssetConflictException(placeholder.Id);
        }

        return new PlaceholderValueContent(
            placeholder.Id,
            format.Format(asset.Value, placeholder),
            tracked.Sha256);
    }

    internal static IReadOnlyList<ComponentPlaceholder> EffectivePlaceholders(
        Module module,
        ComponentTypeKey componentType)
    {
        var hierarchy = module.GetComponentTypeHierarchy(
            componentType.LayerId, componentType.ComponentTypeId);
        return hierarchy[0].EffectivePlaceholders(hierarchy);
    }
}

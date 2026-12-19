namespace Codewise.Application.Development.Usecases;

public sealed record GetComponentPlaceholderValuesRequest(ComponentKey Key);

public sealed class GetComponentPlaceholderValues(
    IModuleRepository modules,
    IPlaceholderValueFormat format,
    IPlaceholderValueStore store)
{
    public IReadOnlyDictionary<string, string> Execute(GetComponentPlaceholderValuesRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.Key.ModuleId);
        var componentType = module.GetComponentTypeKey(
            request.Key.LayerId, request.Key.ComponentTypeId);
        var component = module.FindComponent(
            request.Key.LayerId, request.Key.ComponentTypeId, request.Key.ComponentId);
        var declared = GetPlaceholderValue.EffectivePlaceholders(module, componentType);
        var shapes = declared.ToDictionary(item => item.Id, StringComparer.Ordinal);

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tracked in component.PlaceholderValues)
        {
            var key = PlaceholderValueKey.Create(request.Key, componentType, tracked.Id);
            var placeholder = shapes.TryGetValue(tracked.Id, out var declaredPlaceholder)
                ? declaredPlaceholder
                : null;
            var asset = store.Read(key, placeholder)
                ?? throw new SpecificationAssetNotFoundException(tracked.Id);
            if (!string.Equals(asset.Sha256, tracked.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new SpecificationAssetConflictException(tracked.Id);
            }

            values[tracked.Id] = placeholder is not null
                ? format.Format(asset.Value, placeholder)
                : asset.Value?.ToString() ?? string.Empty;
        }

        return values;
    }
}

namespace Codewise.Application.Development.Usecases;

public sealed record SetPlaceholderValueRequest(
    PlaceholderValueKey Key,
    SpecificationUpdate Update);

/// <summary>Creates or updates one stored placeholder value.</summary>
public sealed class SetPlaceholderValue(
    IModuleRepository modules,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder,
    IPlaceholderValueStore store)
{
    public PlaceholderValueContent Execute(SetPlaceholderValueRequest request)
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
        var declared = GetPlaceholderValue.EffectivePlaceholders(module, componentType);
        var placeholder = declared.SingleOrDefault(item => item.Id == request.Key.PlaceholderId)
            ?? throw new KeyNotFoundException(
                $"Placeholder '{request.Key.PlaceholderId}' is not declared by component type '{componentType.ComponentTypeId}'.");

        if (!format.TryParse(
                request.Update.Content,
                $"placeholders[\"{placeholder.Id}\"]",
                out var parsed,
                out var errors)
            || errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        var binding = binder.Bind(
            [placeholder],
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [placeholder.Id] = parsed
            });
        if (!binding.IsValid)
        {
            var hints = PlaceholderValueBinder.Describe(placeholder);
            throw new InvalidOperationException(
                string.Join("; ", binding.Errors.Append(hints)));
        }

        CapabilityPlaceholderConstraints.ValidatePlaceholderChange(
            module,
            componentKey.LayerId,
            componentKey.ComponentTypeId,
            componentKey.ComponentId,
            placeholder.Id,
            binding.Values[placeholder.Id],
            declared,
            store);
        var valueKey = PlaceholderValueKey.Create(componentKey, componentType, placeholder.Id);
        var asset = store.Save(
            valueKey,
            placeholder,
            binding.Values[placeholder.Id],
            request.Update.ExpectedSha256);
        component.SetPlaceholderValue(new PlaceholderValue(placeholder.Id, asset.Sha256));
        modules.Save(module);
        return new PlaceholderValueContent(
            placeholder.Id,
            format.Format(asset.Value, placeholder),
            asset.Sha256);
    }
}

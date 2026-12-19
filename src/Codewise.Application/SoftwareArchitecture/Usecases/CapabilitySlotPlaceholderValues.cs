using Codewise.Application.Shared.Ports;

namespace Codewise.Application.SoftwareArchitecture.Usecases;

internal sealed record CapabilitySlotPlaceholderResolution(
    IReadOnlyList<CapabilitySlotPlaceholderValue> Values,
    IReadOnlyDictionary<string, string> Contents);

/// <summary>
/// Validates the placeholder values a capability type forces on a slot, stores them through
/// the shared placeholder-value store under the slot identity, and returns the tracked hashes
/// plus the canonical content shown to callers.
/// </summary>
internal static class CapabilitySlotPlaceholderValues
{
    public static CapabilitySlotPlaceholderResolution ResolveAndSave(
        Architecture architecture,
        string capabilityTypeId,
        string slotId,
        string? componentTypeKey,
        IReadOnlyDictionary<string, string>? values,
        IPlaceholderValueFormat format,
        PlaceholderValueBinder binder,
        IPlaceholderValueStore store)
    {
        if (values is null || values.Count == 0)
        {
            return new CapabilitySlotPlaceholderResolution([], new Dictionary<string, string>());
        }

        if (string.IsNullOrWhiteSpace(componentTypeKey))
        {
            throw new InvalidOperationException(
                "A slot must declare a component type before placeholder values can be forced.");
        }

        var key = ComponentTypeKey.Parse(componentTypeKey, nameof(componentTypeKey));
        var hierarchy = architecture.GetComponentTypeHierarchy(key.LayerId, key.ComponentTypeId);
        var declared = hierarchy[0].EffectivePlaceholders(hierarchy);
        var byId = declared.ToDictionary(placeholder => placeholder.Id, StringComparer.Ordinal);
        foreach (var placeholderId in values.Keys)
        {
            if (!byId.ContainsKey(placeholderId))
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholderId}' is not declared by component type '{key}'.");
            }
        }

        var pending = new List<(ComponentPlaceholder Placeholder, object? Value)>();
        foreach (var placeholder in declared)
        {
            if (!values.TryGetValue(placeholder.Id, out var raw))
            {
                continue;
            }

            var path = $"placeholders[\"{placeholder.Id}\"]";
            if (!format.TryParse(raw ?? string.Empty, path, out var parsed, out var parseErrors)
                || parseErrors.Count > 0)
            {
                throw new InvalidOperationException(string.Join("; ", parseErrors));
            }

            var binding = binder.Bind(
                [placeholder],
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    [placeholder.Id] = parsed
                });
            if (!binding.IsValid)
            {
                throw new InvalidOperationException(
                    string.Join("; ", binding.Errors.Append(PlaceholderValueBinder.Describe(placeholder))));
            }

            pending.Add((placeholder, binding.Values[placeholder.Id]));
        }

        var tracked = new List<CapabilitySlotPlaceholderValue>();
        var contents = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (placeholder, value) in pending)
        {
            var valueKey = PlaceholderValueKey.Create(
                architecture.Id, capabilityTypeId, slotId, placeholder.Id);
            var asset = store.Save(valueKey, placeholder, value);
            tracked.Add(new CapabilitySlotPlaceholderValue(placeholder.Id, asset.Sha256));
            contents[placeholder.Id] = format.Format(value, placeholder);
        }

        return new CapabilitySlotPlaceholderResolution(tracked, contents);
    }

    public static void Delete(
        IPlaceholderValueStore store,
        string architectureId,
        string capabilityTypeId,
        string slotId,
        IEnumerable<CapabilitySlotPlaceholderValue> values)
    {
        foreach (var value in values)
        {
            store.Delete(PlaceholderValueKey.Create(
                architectureId, capabilityTypeId, slotId, value.Id));
        }
    }
}

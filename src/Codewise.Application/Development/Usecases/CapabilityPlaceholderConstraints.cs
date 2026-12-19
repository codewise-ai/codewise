namespace Codewise.Application.Development.Usecases;

/// <summary>
/// Guards component placeholder values that existing capabilities already rely on. Binding a
/// capability is enforced in the domain by comparing hashes; changing a component value needs
/// the stored slot value, so this check stays in the write workflows that have the store.
/// </summary>
internal static class CapabilityPlaceholderConstraints
{
    public static void ValidateExistingBindings(
        Module module,
        string layerId,
        string componentTypeId,
        string componentId,
        IReadOnlyList<ComponentPlaceholder> declared,
        IReadOnlyDictionary<string, object?> values,
        IPlaceholderValueStore store)
    {
        var componentTypeKey = ComponentTypeKey.Create(
            module.ArchitectureId, layerId, componentTypeId).ToString();
        foreach (var capabilityType in module.CapabilityTypes)
        {
            var slots = capabilityType.Slots.ToDictionary(slot => slot.Id, StringComparer.Ordinal);
            foreach (var capability in capabilityType.Capabilities)
            {
                foreach (var bound in capability.Components)
                {
                    if (!string.Equals(bound.ComponentId, componentId, StringComparison.Ordinal)
                        || !string.Equals(bound.LayerId, layerId, StringComparison.Ordinal)
                        || !slots.TryGetValue(bound.SlotId, out var slot)
                        || slot.PlaceholderValues.Count == 0
                        || !string.Equals(slot.ComponentTypeId, componentTypeKey, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (var forced in slot.PlaceholderValues)
                    {
                        var placeholder = declared.SingleOrDefault(item => item.Id == forced.Id)
                            ?? throw new InvalidOperationException(
                                $"Slot '{slot.Id}' forces placeholder '{forced.Id}', but component type "
                                + $"'{componentTypeKey}' does not declare it.");
                        var expected = ReadForcedValue(
                            module, capabilityType, slot, forced, placeholder, store);
                        if (!values.TryGetValue(forced.Id, out var actual)
                            || !ValuesEqual(expected, actual))
                        {
                            throw new InvalidOperationException(
                                $"Capability '{capability.Id}' binds component '{componentId}' to slot "
                                + $"'{slot.Id}', which forces placeholder '{forced.Id}' to the declared value.");
                        }
                    }
                }
            }
        }
    }

    public static void ValidatePlaceholderChange(
        Module module,
        string layerId,
        string componentTypeId,
        string componentId,
        string placeholderId,
        object? value,
        IReadOnlyList<ComponentPlaceholder> declared,
        IPlaceholderValueStore store)
    {
        var componentTypeKey = ComponentTypeKey.Create(
            module.ArchitectureId, layerId, componentTypeId).ToString();
        foreach (var capabilityType in module.CapabilityTypes)
        {
            var slots = capabilityType.Slots.ToDictionary(slot => slot.Id, StringComparer.Ordinal);
            foreach (var capability in capabilityType.Capabilities)
            {
                foreach (var bound in capability.Components)
                {
                    if (!string.Equals(bound.ComponentId, componentId, StringComparison.Ordinal)
                        || !string.Equals(bound.LayerId, layerId, StringComparison.Ordinal)
                        || !slots.TryGetValue(bound.SlotId, out var slot)
                        || !string.Equals(slot.ComponentTypeId, componentTypeKey, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var forced = slot.PlaceholderValues
                        .SingleOrDefault(item => item.Id == placeholderId);
                    if (forced is null)
                    {
                        continue;
                    }

                    var placeholder = declared.SingleOrDefault(item => item.Id == placeholderId)
                        ?? throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{placeholderId}', but component type "
                            + $"'{componentTypeKey}' does not declare it.");
                    var expected = ReadForcedValue(
                        module, capabilityType, slot, forced, placeholder, store);
                    if (!ValuesEqual(expected, value))
                    {
                        throw new InvalidOperationException(
                            $"Capability '{capability.Id}' binds component '{componentId}' to slot "
                            + $"'{slot.Id}', which forces placeholder '{placeholderId}' to the declared value.");
                    }
                }
            }
        }
    }

    private static object? ReadForcedValue(
        Module module,
        CapabilityType capabilityType,
        CapabilitySlot slot,
        CapabilitySlotPlaceholderValue forced,
        ComponentPlaceholder placeholder,
        IPlaceholderValueStore store)
    {
        var valueKey = PlaceholderValueKey.Create(
            module.ArchitectureId, capabilityType.Id, slot.Id, forced.Id);
        var asset = store.Read(valueKey, placeholder)
            ?? throw new InvalidOperationException(
                $"Slot '{slot.Id}' forces placeholder '{forced.Id}', but its stored value is missing.");
        if (!string.Equals(asset.Sha256, forced.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Slot '{slot.Id}' forces placeholder '{forced.Id}', but its stored value hash "
                + "does not match the model.");
        }

        return asset.Value;
    }

    private static bool ValuesEqual(object? left, object? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        if (left is string leftText)
        {
            return right is string rightText
                && string.Equals(leftText, rightText, StringComparison.Ordinal);
        }

        if (left is decimal or bool)
        {
            return Equals(left, right);
        }

        if (left is IReadOnlyList<object?> leftList)
        {
            if (right is not IReadOnlyList<object?> rightList || leftList.Count != rightList.Count)
            {
                return false;
            }

            for (var index = 0; index < leftList.Count; index++)
            {
                if (!ValuesEqual(leftList[index], rightList[index]))
                {
                    return false;
                }
            }

            return true;
        }

        if (left is IReadOnlyDictionary<string, object?> leftMap)
        {
            if (right is not IReadOnlyDictionary<string, object?> rightMap
                || leftMap.Count != rightMap.Count)
            {
                return false;
            }

            foreach (var (key, value) in leftMap)
            {
                if (!rightMap.TryGetValue(key, out var rightValue)
                    || !ValuesEqual(value, rightValue))
                {
                    return false;
                }
            }

            return true;
        }

        return Equals(left, right);
    }
}

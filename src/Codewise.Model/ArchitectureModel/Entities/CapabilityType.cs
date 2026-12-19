using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

public sealed class CapabilityType(
    string id,
    string name,
    CapabilityCardinality cardinality = CapabilityCardinality.Many) : DomainEntity(id, name)
{
    private readonly List<CapabilitySlot> _slots = [];
    private readonly List<Capability> _capabilities = [];

    public IReadOnlyList<CapabilitySlot> Slots => _slots;
    public IReadOnlyList<Capability> Capabilities => _capabilities;
    public CapabilityCardinality Cardinality { get; private set; } = cardinality;

    public void Update(string name, CapabilityCardinality cardinality)
    {
        Rename(name);
        Cardinality = cardinality;
    }

    public CapabilitySlot FindSlot(string slotId) =>
        _slots.SingleOrDefault(item => item.Id == slotId)
        ?? throw new KeyNotFoundException(
            $"Slot '{slotId}' was not found in capability type '{Id}'.");

    public Capability? FindCapability(string capabilityId) =>
        _capabilities.SingleOrDefault(item => item.Id == capabilityId);

    public CapabilitySlot CreateSlot(
        string slotId,
        bool optional,
        string? componentTypeKey,
        IReadOnlyList<CapabilitySlotPlaceholderValue>? placeholderValues = null)
    {
        if (_slots.Any(item => string.Equals(item.Id, slotId, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Slot '{slotId}' already exists in capability type '{Id}'.");
        }

        var slot = new CapabilitySlot(
            slotId,
            optional,
            NormalizeComponentTypeKey(componentTypeKey),
            placeholderValues);
        _slots.Add(slot);
        return slot;
    }

    public CapabilitySlot UpdateSlot(
        string slotId,
        bool optional,
        string? componentTypeKey,
        IReadOnlyList<CapabilitySlotPlaceholderValue>? placeholderValues = null)
    {
        var index = _slots.FindIndex(item => string.Equals(item.Id, slotId, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new KeyNotFoundException(
                $"Slot '{slotId}' was not found in capability type '{Id}'.");
        }

        var slot = new CapabilitySlot(
            slotId,
            optional,
            NormalizeComponentTypeKey(componentTypeKey),
            placeholderValues);
        _slots[index] = slot;
        return slot;
    }

    public void RemoveSlot(string slotId)
    {
        if (_capabilities.Any(item => item.Components.Any(
                component => string.Equals(component.SlotId, slotId, StringComparison.Ordinal))))
        {
            throw new InvalidOperationException(
                $"Slot '{slotId}' is filled by a capability and cannot be removed.");
        }

        var removed = _slots.RemoveAll(item => string.Equals(item.Id, slotId, StringComparison.Ordinal));
        if (removed == 0)
        {
            throw new KeyNotFoundException(
                $"Slot '{slotId}' was not found in capability type '{Id}'.");
        }
    }

    internal bool WriteCapability(
        Module module,
        string capabilityId,
        string name,
        IReadOnlyList<CapabilityComponent> components)
    {
        ValidateComponents(module, components);
        var capability = FindCapability(capabilityId);
        EnsureCardinalityAllows(module, capabilityId, components, capability);
        if (capability is null)
        {
            AddCapability(new Capability(capabilityId, name, components));
            return true;
        }

        capability.Update(name, components);
        return false;
    }

    internal void Validate(Module module)
    {
        foreach (var capability in _capabilities)
        {
            ValidateComponents(module, capability.Components);
        }

        ValidateCardinality(module);
    }

    private void EnsureCardinalityAllows(
        Module module,
        string capabilityId,
        IReadOnlyList<CapabilityComponent> components,
        Capability? existing)
    {
        if (Cardinality == CapabilityCardinality.Many)
        {
            return;
        }

        var others = _capabilities
            .Where(capability => !ReferenceEquals(capability, existing))
            .ToArray();
        switch (Cardinality)
        {
            case CapabilityCardinality.OnePerModule:
                if (others.Length > 0)
                {
                    throw new InvalidOperationException(
                        $"Capability type '{Id}' allows only one capability in module '{module.Id}'.");
                }

                break;
            case CapabilityCardinality.OnePerLayer:
                var duplicateLayer = components
                    .Select(component => component.LayerId)
                    .Distinct(StringComparer.Ordinal)
                    .FirstOrDefault(layerId => others.Any(other => other.Components.Any(
                        item => string.Equals(item.LayerId, layerId, StringComparison.Ordinal))));
                if (duplicateLayer is not null)
                {
                    throw new InvalidOperationException(
                        $"Capability type '{Id}' allows one capability per layer; layer "
                        + $"'{duplicateLayer}' already has another capability in module '{module.Id}'.");
                }

                break;
            case CapabilityCardinality.OnePerBoundary:
                var duplicateBoundary = components
                    .Select(component => component.BoundaryId)
                    .Distinct(StringComparer.Ordinal)
                    .FirstOrDefault(boundaryId => others.Any(other => other.Components.Any(
                        item => string.Equals(item.BoundaryId, boundaryId, StringComparison.Ordinal))));
                if (duplicateBoundary is not null)
                {
                    throw new InvalidOperationException(
                        $"Capability type '{Id}' allows one capability per boundary binding; boundary binding "
                        + $"'{duplicateBoundary}' already has another capability in module '{module.Id}'.");
                }

                break;
        }
    }

    private void ValidateCardinality(Module module)
    {
        if (Cardinality == CapabilityCardinality.Many)
        {
            return;
        }

        if (Cardinality == CapabilityCardinality.OnePerModule && _capabilities.Count > 1)
        {
            throw new InvalidOperationException(
                $"Capability type '{Id}' allows only one capability in module '{module.Id}'.");
        }

        if (Cardinality is CapabilityCardinality.OnePerLayer or CapabilityCardinality.OnePerBoundary)
        {
            var selectScope = Cardinality == CapabilityCardinality.OnePerLayer
                ? (Func<CapabilityComponent, string>)(component => component.LayerId)
                : component => component.BoundaryId;
            var scopeLabel = Cardinality == CapabilityCardinality.OnePerLayer
                ? "layer"
                : "boundary binding";
            var duplicated = _capabilities
                .SelectMany(capability => capability.Components
                    .Select(component => (capability.Id, Scope: selectScope(component))))
                .GroupBy(item => item.Scope, StringComparer.Ordinal)
                .FirstOrDefault(group => group.Select(item => item.Id)
                    .Distinct(StringComparer.Ordinal).Count() > 1);
            if (duplicated is not null)
            {
                throw new InvalidOperationException(
                    $"Capability type '{Id}' allows one capability per {scopeLabel}; {scopeLabel} "
                    + $"'{duplicated.Key}' has more than one capability in module '{module.Id}'.");
            }
        }
    }

    private void ValidateComponents(
        Module module,
        IReadOnlyList<CapabilityComponent> components)
    {
        if (components.Count == 0)
        {
            throw new InvalidOperationException(
                $"Capability in capability type '{Id}' must reference at least one component.");
        }

        if (components.Select(item => item.SlotId).Distinct(StringComparer.Ordinal).Count()
            != components.Count)
        {
            throw new InvalidOperationException(
                $"Capability components in capability type '{Id}' reference a slot more than once.");
        }

        var slots = _slots.ToDictionary(slot => slot.Id, StringComparer.Ordinal);
        foreach (var component in components)
        {
            if (!slots.TryGetValue(component.SlotId, out var slot))
            {
                throw new KeyNotFoundException(
                    $"Slot '{component.SlotId}' was not found in capability type '{Id}'.");
            }

            var requiredType = RequiredComponentType(slot);
            EnsureComponentFitsSlot(module, slot, requiredType, component);
        }
    }

    private static ComponentTypeKey RequiredComponentType(CapabilitySlot slot) =>
        slot.ComponentTypeId is null
            ? throw new InvalidOperationException(
                $"Slot '{slot.Id}' must declare the component type it requires.")
            : ComponentTypeKey.Parse(slot.ComponentTypeId, nameof(slot));

    /// <summary>
    /// A capability targets the component inside the slot's declared type, so two component
    /// types may reuse the same component id without making the reference ambiguous. The
    /// declared layer and boundary must match the component's actual layer and boundary.
    /// </summary>
    private static void EnsureComponentFitsSlot(
        Module module,
        CapabilitySlot slot,
        ComponentTypeKey requiredType,
        CapabilityComponent item)
    {
        var actualType = ComponentTypeKey.Create(
            module.ArchitectureId, requiredType.LayerId, requiredType.ComponentTypeId);
        if (!string.Equals(slot.ComponentTypeId, actualType.ToString(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Slot '{slot.Id}' requires a component of type '{RequiredTypeId(slot.ComponentTypeId)}', "
                + $"but component '{item.ComponentId}' is of type '{actualType.ComponentTypeId}'.");
        }

        Component component;
        try
        {
            component = module.FindComponent(
                requiredType.LayerId, requiredType.ComponentTypeId, item.ComponentId);
        }
        catch (KeyNotFoundException) when (
            module.Components.Any(candidate => candidate.Id == item.ComponentId))
        {
            throw new InvalidOperationException(
                $"Slot '{slot.Id}' requires a component of type '{RequiredTypeId(slot.ComponentTypeId)}', "
                + $"but component '{item.ComponentId}' belongs to a different component type.");
        }

        if (!string.Equals(item.LayerId, requiredType.LayerId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Capability component '{item.ComponentId}' declares layer '{item.LayerId}', "
                + $"but slot '{slot.Id}' requires layer '{requiredType.LayerId}'.");
        }

        if (!string.Equals(item.BoundaryId, component.BoundaryBindingId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Capability component '{item.ComponentId}' declares boundary '{item.BoundaryId}', "
                + $"but the component belongs to boundary binding '{component.BoundaryBindingId}'.");
        }

        foreach (var forced in slot.PlaceholderValues)
        {
            var tracked = component.PlaceholderValues.SingleOrDefault(value => value.Id == forced.Id)
                ?? throw new InvalidOperationException(
                    $"Slot '{slot.Id}' forces placeholder '{forced.Id}' on component "
                    + $"'{component.Id}', but the component has no stored value for it.");
            if (!string.Equals(tracked.Sha256, forced.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Slot '{slot.Id}' forces placeholder '{forced.Id}' of component type "
                    + $"'{RequiredTypeId(slot.ComponentTypeId)}' to the declared value, but component "
                    + $"'{component.Id}' has a different value.");
            }
        }
    }

    /// <summary>Validates the slot declarations alone; capabilities live on the module.</summary>
    public void ValidateSlots()
    {
        if (_slots.Select(slot => slot.Id).Distinct(StringComparer.Ordinal).Count() != _slots.Count)
        {
            throw new InvalidOperationException(
                $"Slot ids are not unique in capability type '{Id}'.");
        }
    }

    internal void AddSlot(CapabilitySlot slot) => _slots.Add(slot);

    internal void AddCapability(Capability capability) => _capabilities.Add(capability);

    private static string? NormalizeComponentTypeKey(string? componentTypeKey) =>
        string.IsNullOrWhiteSpace(componentTypeKey)
            ? null
            : ComponentTypeKey.Parse(componentTypeKey, nameof(componentTypeKey)).ToString();

    private static string RequiredTypeId(string? componentTypeId) =>
        ComponentTypeKey.TryParse(componentTypeId, out var componentTypeUri)
            ? componentTypeUri!.ComponentTypeId
            : "unknown";
}

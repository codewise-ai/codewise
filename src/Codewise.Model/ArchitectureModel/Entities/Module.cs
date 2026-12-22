using Codewise.Model.BoundaryCatalog;
using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A software module: an independently runnable part of the system. It owns the components
/// that live in it and the capabilities it exposes, and it points at exactly one standalone
/// <see cref="Architecture"/> for its structure. The structure is never copied into the
/// module; the members below that reach layers or component types are delegations.
/// <see cref="RootPath"/> places the module's architecture paths inside the workspace;
/// everything under that root remains the architecture's own layout.
/// </summary>
public sealed class Module(
    string id,
    string name,
    Architecture architecture,
    ModuleRootPath? rootPath = null) : DomainEntity(id, name)
{
    private readonly Architecture _architecture = architecture
        ?? throw new ArgumentNullException(nameof(architecture));

    private readonly List<BoundaryBinding> _boundaryBindings =
    [
        new BoundaryBinding(BoundaryIds.Shared, BoundaryIds.SharedName, BoundaryIds.Shared),
        new BoundaryBinding(BoundaryIds.Composition, BoundaryIds.CompositionName, BoundaryIds.Composition)
    ];

    /// <summary>
    /// Creates a module that owns a private architecture with the same id. Used while a
    /// module has no shared definition yet, and by tests that build a minimal model.
    /// </summary>
    public Module(string id, string name) : this(id, name, new Architecture(id, name))
    {
    }

    public string ArchitectureId => _architecture.Id;

    /// <summary>The workspace-relative folder this module's architecture paths start at.</summary>
    public ModuleRootPath RootPath { get; private set; } = rootPath ?? ModuleRootPath.Default;

    /// <summary>
    /// Changes the module root. Existing component source paths are recorded relative to the
    /// workspace, so a module with components must be emptied before its root moves.
    /// </summary>
    public void SetRootPath(string? rootPath)
    {
        var next = ModuleRootPath.Create(rootPath);
        if (next == RootPath)
        {
            return;
        }

        if (Components.Count > 0)
        {
            throw new InvalidOperationException(
                $"Module '{Id}' still has components; its root path cannot be changed.");
        }

        RootPath = next;
    }

    /// <summary>The standalone architecture this module is built on.</summary>
    public Architecture Architecture => _architecture;

    public IReadOnlyList<Layer> Layers => _architecture.Layers;
    public IReadOnlyList<CapabilityType> CapabilityTypes => _architecture.CapabilityTypes;

    /// <summary>
    /// The workspace boundaries this module uses. Every module always binds Shared and
    /// Composition; users add a binding per additional workspace boundary.
    /// </summary>
    public IReadOnlyList<BoundaryBinding> BoundaryBindings => _boundaryBindings;

    public BoundaryBinding FindBoundaryBinding(string boundaryBindingId) =>
        _boundaryBindings.SingleOrDefault(item => item.Id == boundaryBindingId)
        ?? throw new KeyNotFoundException(
            $"Boundary binding '{boundaryBindingId}' was not found in module '{Id}'.");

    /// <summary>The workspace boundary id a module-local binding points at.</summary>
    public string ResolveBoundaryId(string boundaryBindingId) =>
        FindBoundaryBinding(boundaryBindingId).TargetBoundaryId;

    public void AddBoundaryBinding(string boundaryBindingId, string name, string targetBoundaryId)
    {
        EnsureBoundaryBindingIdAvailable(boundaryBindingId);
        if (BoundaryIds.IsReserved(boundaryBindingId))
        {
            throw new InvalidOperationException(
                $"Reserved boundary binding '{boundaryBindingId}' already exists and cannot be added.");
        }

        EnsureTargetAvailable(targetBoundaryId);
        _boundaryBindings.Add(new BoundaryBinding(boundaryBindingId, name, targetBoundaryId));
    }

    /// <summary>
    /// Renames a binding id and/or its display name, and retargets it. The local id is part of
    /// the model identity, so every component that referenced the old id moves to the new one.
    /// The implicit Shared and Composition bindings keep their target but may be renamed.
    /// </summary>
    public void UpdateBoundaryBinding(
        string boundaryBindingId,
        string newBindingId,
        string name,
        string targetBoundaryId)
    {
        var binding = FindBoundaryBinding(boundaryBindingId);
        var idChanged = !string.Equals(binding.Id, newBindingId, StringComparison.Ordinal);

        if (BoundaryIds.IsReserved(binding.TargetBoundaryId)
            && !string.Equals(binding.TargetBoundaryId, targetBoundaryId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Reserved boundary '{binding.TargetBoundaryId}' cannot be retargeted "
                + $"in module '{Id}'.");
        }

        if (idChanged)
        {
            EnsureBoundaryBindingIdAvailable(newBindingId);
            if (BoundaryIds.IsReserved(newBindingId)
                && !string.Equals(newBindingId, targetBoundaryId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Reserved boundary binding id '{newBindingId}' cannot be used for "
                    + $"boundary '{targetBoundaryId}' in module '{Id}'.");
            }
        }

        EnsureTargetAvailable(targetBoundaryId, binding);
        binding.Update(newBindingId, name, targetBoundaryId);

        if (idChanged)
        {
            foreach (var component in Components
                         .Where(component => component.BoundaryBindingId == boundaryBindingId))
            {
                component.RebindBoundary(newBindingId);
            }
        }
    }

    public void RemoveBoundaryBinding(string boundaryBindingId)
    {
        var binding = FindBoundaryBinding(boundaryBindingId);
        EnsureBindingRemovable(binding);
        if (Components.Any(component => component.BoundaryBindingId == boundaryBindingId))
        {
            throw new InvalidOperationException(
                $"Boundary binding '{boundaryBindingId}' is used by a component and cannot be removed.");
        }

        _boundaryBindings.Remove(binding);
    }

    /// <summary>
    /// Restores a persisted binding. Hydration only; the editing path validates. The implicit
    /// Shared and Composition bindings start with their default ids, so a persisted binding
    /// for the same target replaces that default and keeps a customized local id.
    /// </summary>
    public void RestoreBoundaryBinding(string boundaryBindingId, string name, string targetBoundaryId)
    {
        var byId = _boundaryBindings.FirstOrDefault(item => item.Id == boundaryBindingId);
        if (byId is not null)
        {
            if (!string.Equals(byId.TargetBoundaryId, targetBoundaryId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Boundary binding '{boundaryBindingId}' already points at "
                    + $"'{byId.TargetBoundaryId}' in module '{Id}'.");
            }

            byId.Update(boundaryBindingId, name, targetBoundaryId);
            return;
        }

        var byTarget = _boundaryBindings.FirstOrDefault(
            item => item.TargetBoundaryId == targetBoundaryId);
        if (byTarget is not null)
        {
            if (Components.Any(component => component.BoundaryBindingId == byTarget.Id))
            {
                throw new InvalidOperationException(
                    $"Boundary binding '{byTarget.Id}' is used by a component "
                    + $"and cannot be replaced in module '{Id}'.");
            }

            _boundaryBindings.Remove(byTarget);
        }

        _boundaryBindings.Add(new BoundaryBinding(boundaryBindingId, name, targetBoundaryId));
    }

    /// <summary>
    /// Every component of the module, read through its architecture's component types.
    /// Components belong to the module; they are projected here for the model's existing
    /// tree-shaped queries.
    /// </summary>
    public IReadOnlyList<Component> Components => _architecture.Layers
        .SelectMany(layer => layer.ComponentTypes)
        .SelectMany(type => type.Components)
        .ToArray();

    public Layer FindLayer(string layerId) => _architecture.FindLayer(layerId);

    public ComponentType FindComponentType(string layerId, string componentTypeId) =>
        _architecture.FindComponentType(layerId, componentTypeId);

    public Component FindComponent(string componentId) => FindComponentWithType(componentId).Component;

    public CapabilityType FindCapabilityType(string capabilityTypeId) =>
        _architecture.FindCapabilityType(capabilityTypeId);

    public ComponentTypeKey GetComponentTypeKey(string layerId, string componentTypeId) =>
        _architecture.GetComponentTypeKey(FindComponentType(layerId, componentTypeId));

    public ComponentTypeKey GetComponentTypeKey(string componentId) =>
        FindComponentWithType(componentId).TypeUri;

    public ComponentTypeKey GetComponentTypeKey(ComponentType componentType) =>
        _architecture.GetComponentTypeKey(componentType);

    public IReadOnlyList<ComponentType> GetComponentTypeHierarchy(
        string layerId, string componentTypeId) =>
        _architecture.GetComponentTypeHierarchy(layerId, componentTypeId);

    public ComponentType AddComponentType(
        string layerId,
        string componentTypeId,
        string name,
        string? kind,
        string? filePathTemplate,
        string? baseComponentTypeKey,
        IReadOnlyList<ComponentPlaceholder>? placeholders,
        bool requiresTemplate = false) =>
        _architecture.AddComponentType(
            layerId, componentTypeId, name, kind, filePathTemplate, baseComponentTypeKey, placeholders,
            requiresTemplate);

    public void UpdateComponentType(
        string layerId,
        string componentTypeId,
        string name,
        string? kind,
        string? filePathTemplate,
        string? baseComponentTypeKey,
        IReadOnlyList<ComponentPlaceholder>? placeholders,
        bool requiresTemplate = false) =>
        _architecture.UpdateComponentType(
            layerId, componentTypeId, name, kind, filePathTemplate, baseComponentTypeKey, placeholders,
            requiresTemplate);

    public void UpdateComponentTypePathTemplate(
        string layerId, string componentTypeId, string content) =>
        _architecture.UpdateComponentTypePathTemplate(layerId, componentTypeId, content);

    public void SetComponentTypeIncomplete(
        string layerId, string componentTypeId, bool isIncomplete) =>
        _architecture.SetComponentTypeIncomplete(layerId, componentTypeId, isIncomplete);

    public IReadOnlyList<Layer> EffectiveLayerDependencies(string layerId) =>
        _architecture.EffectiveLayerDependencies(layerId);

    public void AddLayer(Layer layer) => _architecture.AddLayer(layer);

    public void UpdateLayer(
        string layerId,
        string name,
        LayerKind kind,
        IReadOnlyList<string> dependencies) =>
        _architecture.UpdateLayer(layerId, name, kind, dependencies);

    public CapabilityType CreateCapabilityType(string capabilityTypeId, string name) =>
        _architecture.CreateCapabilityType(capabilityTypeId, name);

    /// <summary>Adds a capability type to the module's architecture (model-internal wiring).</summary>
    internal void AddCapabilityType(CapabilityType capabilityType) =>
        _architecture.RestoreCapabilityType(capabilityType);

    public void RegisterComponent(
        string layerId,
        string componentTypeId,
        string componentId,
        string name,
        string boundaryBindingId,
        SourceFile sourceFile)
    {
        EnsureComponentIdAvailable(layerId, componentTypeId, componentId);
        _ = WriteComponent(layerId, componentTypeId, componentId, name, boundaryBindingId, sourceFile);
    }

    public bool WriteComponent(
        string layerId,
        string componentTypeId,
        string componentId,
        string name,
        string boundaryBindingId,
        SourceFile sourceFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(sourceFile);
        _ = FindBoundaryBinding(boundaryBindingId);
        var componentType = FindComponentType(layerId, componentTypeId);
        var component = componentType.Components.SingleOrDefault(item => item.Id == componentId);
        EnsureComponentIdAvailable(layerId, componentTypeId, componentId, component);
        EnsureSourcePathAvailable(sourceFile.RelativePath, component);
        EnsureCardinalityAllows(layerId, componentType, boundaryBindingId, component);
        if (component is null)
        {
            componentType.AddComponent(new Component(componentId, name, boundaryBindingId, sourceFile));
            return true;
        }

        component.Update(name, boundaryBindingId, sourceFile);
        SynchronizeCapabilityBoundary(layerId, componentTypeId, componentId, boundaryBindingId);
        return false;
    }

    private void SynchronizeCapabilityBoundary(
        string layerId,
        string componentTypeId,
        string componentId,
        string boundaryBindingId)
    {
        var componentTypeKey = ComponentTypeKey
            .Create(ArchitectureId, layerId, componentTypeId)
            .ToString();
        foreach (var capabilityType in _architecture.CapabilityTypes)
        {
            var slots = capabilityType.Slots.ToDictionary(slot => slot.Id, StringComparer.Ordinal);
            foreach (var capability in capabilityType.Capabilities)
            {
                var changed = false;
                var next = capability.Components.Select(item =>
                {
                    if (string.Equals(item.ComponentId, componentId, StringComparison.Ordinal)
                        && string.Equals(item.LayerId, layerId, StringComparison.Ordinal)
                        && slots.TryGetValue(item.SlotId, out var slot)
                        && string.Equals(slot.ComponentTypeId, componentTypeKey, StringComparison.Ordinal)
                        && !string.Equals(item.BoundaryId, boundaryBindingId, StringComparison.Ordinal))
                    {
                        changed = true;
                        return new CapabilityComponent(
                            item.SlotId, item.ComponentId, item.LayerId, boundaryBindingId);
                    }

                    return item;
                }).ToArray();
                if (changed)
                {
                    capability.Update(capability.Name, next);
                }
            }
        }
    }

    /// <summary>
    /// Restores a persisted component into its component type. Persistence hydration only;
    /// the editing path is <see cref="WriteComponent"/>.
    /// </summary>
    public void RestoreComponent(string layerId, string componentTypeId, Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        FindComponentType(layerId, componentTypeId).AddComponent(component);
    }

    public bool WriteCapability(
        string capabilityTypeId,
        string capabilityId,
        string name,
        IReadOnlyList<CapabilityComponent> components) =>
        FindCapabilityType(capabilityTypeId).WriteCapability(this, capabilityId, name, components);

    /// <summary>
    /// Restores a persisted capability into its capability type. Persistence hydration only.
    /// </summary>
    public void RestoreCapability(string capabilityTypeId, Capability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        FindCapabilityType(capabilityTypeId).AddCapability(capability);
    }

    private void EnsureBoundaryBindingIdAvailable(string boundaryBindingId)
    {
        if (_boundaryBindings.Any(binding => binding.Id == boundaryBindingId))
        {
            throw new InvalidOperationException(
                $"Boundary binding '{boundaryBindingId}' already exists in module '{Id}'.");
        }
    }

    private void EnsureTargetAvailable(string targetBoundaryId, BoundaryBinding? except = null)
    {
        if (_boundaryBindings.Any(binding => !ReferenceEquals(binding, except)
            && binding.TargetBoundaryId == targetBoundaryId))
        {
            throw new InvalidOperationException(
                $"Boundary '{targetBoundaryId}' is already bound in module '{Id}'.");
        }
    }

    private static void EnsureBindingRemovable(BoundaryBinding binding)
    {
        if (BoundaryIds.IsReserved(binding.TargetBoundaryId))
        {
            throw new InvalidOperationException(
                $"Reserved boundary '{binding.TargetBoundaryId}' is implicit in every module "
                + "and cannot be unbound.");
        }
    }

    private void EnsureCardinalityAllows(
        string layerId,
        ComponentType componentType,
        string boundaryBindingId,
        Component? existing)
    {
        var hierarchy = GetComponentTypeHierarchy(layerId, componentType.Id);
        var cardinality = componentType.EffectiveCardinality(hierarchy);
        if (cardinality == ComponentCardinality.Many)
        {
            return;
        }

        var others = componentType.Components
            .Where(component => !ReferenceEquals(component, existing))
            .ToArray();
        switch (cardinality)
        {
            case ComponentCardinality.OnePerBoundary:
                var occupied = others.FirstOrDefault(
                    component => string.Equals(
                        component.BoundaryBindingId, boundaryBindingId, StringComparison.Ordinal));
                if (occupied is not null)
                {
                    throw new InvalidOperationException(
                        $"Component type '{componentType.Id}' allows one component per boundary binding; "
                        + $"boundary binding '{boundaryBindingId}' already has component "
                        + $"'{occupied.Id}' in module '{Id}'.");
                }

                break;
            case ComponentCardinality.OnePerLayer:
                if (others.Length > 0)
                {
                    throw new InvalidOperationException(
                        $"Component type '{componentType.Id}' allows only one component in layer "
                        + $"'{layerId}' of module '{Id}'.");
                }

                break;
            case ComponentCardinality.OnePerModule:
                if (others.Length > 0)
                {
                    throw new InvalidOperationException(
                        $"Component type '{componentType.Id}' allows only one component in module '{Id}'.");
                }

                break;
        }
    }

    internal void EnsureComponentIdAvailable(
        string layerId,
        string componentTypeId,
        string componentId,
        Component? except = null)
    {
        var componentType = FindComponentType(layerId, componentTypeId);
        if (componentType.Components.Any(
                component => component.Id == componentId && !ReferenceEquals(component, except)))
        {
            throw new InvalidOperationException(
                $"Component ID '{componentId}' already exists in component type "
                + $"'{layerId}/{componentTypeId}' of module '{Id}'.");
        }
    }

    /// <summary>
    /// Finds a component in its component type. Component ids are unique within a type, not
    /// across the module, so the type is always part of the lookup.
    /// </summary>
    public Component FindComponent(string layerId, string componentTypeId, string componentId) =>
        FindComponentType(layerId, componentTypeId).FindComponent(componentId);

    /// <summary>
    /// Finds a component when its type is not part of the caller's context. The id must be
    /// unique in the module, which is no longer guaranteed once two types reuse it.
    /// </summary>
    internal (Component Component, ComponentTypeKey TypeUri) FindComponentWithType(string componentId)
    {
        var matches = _architecture.Layers
            .SelectMany(layer => layer.ComponentTypes.Select(type => (Layer: layer, Type: type)))
            .SelectMany(item => item.Type.Components.Select(component =>
                (Component: component, item.Type, item.Layer)))
            .Where(item => item.Component.Id == componentId)
            .ToArray();
        var found = matches.Length switch
        {
            1 => matches[0],
            0 => throw new KeyNotFoundException($"Component '{componentId}' was not found in module '{Id}'."),
            _ => throw new InvalidOperationException(
                $"Component id '{componentId}' is not unique in module '{Id}'.")
        };
        return (found.Component, ComponentTypeKey.Create(ArchitectureId, found.Layer.Id, found.Type.Id));
    }

    private void EnsureSourcePathAvailable(string relativePath, Component? except)
    {
        if (Components.Any(component => !ReferenceEquals(component, except)
            && string.Equals(component.SourceFile?.RelativePath ?? string.Empty,
                relativePath, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Source path '{relativePath}' is already registered to another component.");
        }
    }

    public void Validate()
    {
        _architecture.Validate();

        var components = Components;

        foreach (var componentType in _architecture.Layers.SelectMany(layer => layer.ComponentTypes))
        {
            if (componentType.Components.Select(component => component.Id)
                    .Distinct(StringComparer.Ordinal).Count() != componentType.Components.Count)
            {
                throw new InvalidOperationException(
                    $"Component ids are not unique in component type '{componentType.Id}' "
                    + $"of module '{Id}'.");
            }
        }

        foreach (var layer in _architecture.Layers)
        {
            foreach (var componentType in layer.ComponentTypes)
            {
                var hierarchy = _architecture.GetComponentTypeHierarchy(layer.Id, componentType.Id);
                var cardinality = componentType.EffectiveCardinality(hierarchy);
                if (cardinality == ComponentCardinality.OnePerBoundary)
                {
                    var duplicated = componentType.Components
                        .GroupBy(component => component.BoundaryBindingId, StringComparer.Ordinal)
                        .FirstOrDefault(group => group.Count() > 1);
                    if (duplicated is not null)
                    {
                        throw new InvalidOperationException(
                            $"Component type '{componentType.Id}' allows one component per boundary binding; "
                            + $"boundary binding '{duplicated.Key}' has more than one component "
                            + $"in module '{Id}'.");
                    }
                }
                else if (cardinality != ComponentCardinality.Many
                    && componentType.Components.Count > 1)
                {
                    throw new InvalidOperationException(
                        $"Component type '{componentType.Id}' allows only one component "
                        + $"in module '{Id}'.");
                }
            }
        }

        foreach (var reservedId in new[] { BoundaryIds.Shared, BoundaryIds.Composition })
        {
            if (!_boundaryBindings.Any(binding => binding.TargetBoundaryId == reservedId))
            {
                throw new InvalidOperationException(
                    $"Module '{Id}' must bind the reserved '{reservedId}' boundary.");
            }
        }

        if (_boundaryBindings.Select(binding => binding.Id).Distinct(StringComparer.Ordinal).Count()
            != _boundaryBindings.Count)
        {
            throw new InvalidOperationException(
                $"Boundary binding ids are not unique in module '{Id}'.");
        }

        if (_boundaryBindings.Select(binding => binding.TargetBoundaryId)
                .Distinct(StringComparer.Ordinal).Count() != _boundaryBindings.Count)
        {
            throw new InvalidOperationException(
                $"A workspace boundary is bound more than once in module '{Id}'.");
        }

        foreach (var component in components)
        {
            if (!_boundaryBindings.Any(binding => binding.Id == component.BoundaryBindingId))
            {
                throw new KeyNotFoundException(
                    $"Boundary binding '{component.BoundaryBindingId}' for component "
                    + $"'{component.Id}' was not found in module '{Id}'.");
            }
        }

        foreach (var capabilityType in _architecture.CapabilityTypes)
        {
            capabilityType.Validate(this);
        }
    }
}

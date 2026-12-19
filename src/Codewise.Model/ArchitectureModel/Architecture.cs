using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A standalone, reusable software architecture: layers, component types and capability
/// types. It owns the structure only. Components and capabilities belong to a module and
/// reference this architecture, so one architecture can back one module or many.
/// </summary>
public sealed class Architecture(string id, string name) : DomainEntity(id, name)
{
    private readonly List<Layer> _layers = [];
    private readonly List<CapabilityType> _capabilityTypes = [];

    public IReadOnlyList<Layer> Layers => _layers;
    public IReadOnlyList<CapabilityType> CapabilityTypes => _capabilityTypes;

    /// <summary>Renames the architecture; the id and every reference to it stay the same.</summary>
    public new void Rename(string name) => base.Rename(name);

    public Layer FindLayer(string layerId) =>
        _layers.SingleOrDefault(item => item.Id == layerId)
        ?? throw new KeyNotFoundException($"Layer in architecture '{Id}' '{layerId}' was not found.");

    public ComponentType FindComponentType(string layerId, string componentTypeId) =>
        FindLayer(layerId).FindComponentType(componentTypeId);

    public CapabilityType FindCapabilityType(string capabilityTypeId) =>
        _capabilityTypes.SingleOrDefault(item => item.Id == capabilityTypeId)
        ?? throw new KeyNotFoundException(
            $"Capability type in architecture '{Id}' '{capabilityTypeId}' was not found.");

    public ComponentTypeKey GetComponentTypeKey(ComponentType componentType)
    {
        ArgumentNullException.ThrowIfNull(componentType);
        var location = _layers
            .SelectMany(layer => layer.ComponentTypes.Select(type => (Layer: layer, Type: type)))
            .FirstOrDefault(item => ReferenceEquals(item.Type, componentType));
        return location.Type is null
            ? throw new InvalidOperationException(
                $"Component type '{componentType.Id}' is outside architecture '{Id}'.")
            : ComponentTypeKey.Create(Id, location.Layer.Id, componentType.Id);
    }

    public IReadOnlyList<ComponentType> GetComponentTypeHierarchy(
        string layerId, string componentTypeId)
    {
        var current = FindComponentType(layerId, componentTypeId);
        var hierarchy = new List<ComponentType>();
        var visited = new HashSet<ComponentTypeKey>();
        while (true)
        {
            if (!visited.Add(GetComponentTypeKey(current)))
            {
                throw new InvalidOperationException("The component type inheritance chain contains a cycle.");
            }

            hierarchy.Add(current);
            if (current.BaseComponentType is null) return hierarchy;
            current = FindBaseComponentType(current.BaseComponentType);
        }
    }

    public ComponentType AddComponentType(
        string layerId,
        string componentTypeId,
        string name,
        string? kind,
        string? filePathTemplate,
        string? baseComponentTypeKey,
        IReadOnlyList<ComponentPlaceholder>? placeholders,
        bool requiresTemplate = false,
        ComponentCardinality? cardinality = null)
    {
        kind = ParseOrConcrete(kind);
        ValidateComponentTypeInput(name, kind, filePathTemplate);
        var layer = FindLayer(layerId);
        layer.EnsureComponentTypeIdAvailable(componentTypeId);
        var componentType = new ComponentType(
            componentTypeId, name, kind, filePathTemplate, ResolveBaseComponentType(baseComponentTypeKey),
            requiresTemplate: requiresTemplate, cardinality: cardinality);
        componentType.ReplacePlaceholders(placeholders);
        layer.AddComponentType(componentType);
        return componentType;
    }

    public void UpdateComponentType(
        string layerId,
        string componentTypeId,
        string name,
        string? kind,
        string? filePathTemplate,
        string? baseComponentTypeKey,
        IReadOnlyList<ComponentPlaceholder>? placeholders,
        bool requiresTemplate = false,
        ComponentCardinality? cardinality = null)
    {
        kind = ParseOrConcrete(kind);
        ValidateComponentTypeInput(name, kind, filePathTemplate);
        var componentType = FindComponentType(layerId, componentTypeId);
        var baseComponentType = ResolveBaseComponentType(baseComponentTypeKey);
        EnsureNoInheritanceCycle(
            ComponentTypeKey.Create(Id, layerId, componentTypeId), baseComponentType,
            $"Component type '{componentTypeId}' cannot inherit from itself or one of its descendants.");
        componentType.Update(
            name, kind, filePathTemplate, baseComponentType, requiresTemplate, cardinality);
        componentType.ReplacePlaceholders(placeholders);
    }

    public void UpdateComponentTypePathTemplate(
        string layerId, string componentTypeId, string content) =>
        FindComponentType(layerId, componentTypeId).SetFilePathTemplate(content);

    public void SetComponentTypeIncomplete(
        string layerId, string componentTypeId, bool isIncomplete) =>
        FindComponentType(layerId, componentTypeId).SetIncomplete(isIncomplete);

    /// <summary>
    /// Returns the layers a layer depends on after applying the architectural rules:
    /// Bottom is implicit for every regular layer, Top depends on every other layer,
    /// and Bottom depends on nothing.
    /// </summary>
    public IReadOnlyList<Layer> EffectiveLayerDependencies(string layerId)
    {
        var layer = FindLayer(layerId);
        return layer.Kind switch
        {
            LayerKind.Bottom => [],
            LayerKind.Top => _layers.Where(item => item.Id != layer.Id).ToArray(),
            _ => RegularLayerDependencies(layer)
        };
    }

    private IReadOnlyList<Layer> RegularLayerDependencies(Layer layer)
    {
        var dependencies = new List<Layer>();
        var bottom = _layers.FirstOrDefault(item => item.Kind == LayerKind.Bottom);
        if (bottom is not null)
        {
            dependencies.Add(bottom);
        }

        dependencies.AddRange(layer.Dependencies
            .Select(FindLayer)
            .Where(item => item.Kind == LayerKind.Regular));
        return dependencies;
    }

    public void AddLayer(Layer layer)
    {
        if (_layers.Any(item => item.Id == layer.Id))
        {
            throw new InvalidOperationException($"Layer '{layer.Id}' already exists in architecture '{Id}'.");
        }

        EnsureLayerKindAvailable(layer.Kind, layer.Id);
        _layers.Add(layer);
    }

    public void UpdateLayer(
        string layerId,
        string name,
        LayerKind kind,
        IReadOnlyList<string> dependencies)
    {
        var layer = FindLayer(layerId);
        EnsureLayerKindAvailable(kind, layerId);
        ValidateLayerDependencies(layerId, kind, dependencies);
        if (kind != LayerKind.Regular)
        {
            foreach (var other in _layers.Where(item => item.Id != layerId))
            {
                other.RemoveDependency(layerId);
            }
        }

        layer.Update(name, kind, kind == LayerKind.Regular ? dependencies : []);
    }

    private void EnsureLayerKindAvailable(LayerKind kind, string layerId)
    {
        if (kind == LayerKind.Regular)
        {
            return;
        }

        if (_layers.Any(item => item.Id != layerId && item.Kind == kind))
        {
            throw new InvalidOperationException(
                $"Architecture '{Id}' already has a {kind.ToDisplay()} layer.");
        }
    }

    private void ValidateLayerDependencies(
        string layerId,
        LayerKind kind,
        IReadOnlyList<string> dependencies)
    {
        if (kind != LayerKind.Regular)
        {
            if (dependencies.Count > 0)
            {
                throw new InvalidOperationException(
                    $"A {kind.ToDisplay()} layer cannot declare dependencies; its dependencies are contractual.");
            }

            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependencyId in dependencies)
        {
            if (string.IsNullOrWhiteSpace(dependencyId))
            {
                throw new ArgumentException("A layer dependency id cannot be empty.", nameof(dependencies));
            }

            if (dependencyId == layerId)
            {
                throw new InvalidOperationException($"Layer '{layerId}' cannot depend on itself.");
            }

            if (!seen.Add(dependencyId))
            {
                throw new InvalidOperationException(
                    $"Layer '{layerId}' declares dependency '{dependencyId}' more than once.");
            }

            var dependency = FindLayer(dependencyId);
            if (dependency.Kind == LayerKind.Bottom)
            {
                throw new InvalidOperationException(
                    $"Layer '{layerId}' cannot declare Bottom layer '{dependencyId}'; Bottom is implicit.");
            }

            if (dependency.Kind == LayerKind.Top)
            {
                throw new InvalidOperationException(
                    $"Layer '{layerId}' cannot depend on Top layer '{dependencyId}'.");
            }
        }

        EnsureNoLayerDependencyCycle(layerId, dependencies);
    }

    private void EnsureNoLayerDependencyCycle(string layerId, IReadOnlyList<string> dependencies)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(dependencies);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current == layerId)
            {
                throw new InvalidOperationException(
                    $"Layer dependencies for '{layerId}' contain a cycle.");
            }

            if (!visited.Add(current))
            {
                continue;
            }

            foreach (var next in FindLayer(current).Dependencies)
            {
                pending.Push(next);
            }
        }
    }

    public CapabilityType CreateCapabilityType(
        string capabilityTypeId,
        string name,
        CapabilityCardinality cardinality = CapabilityCardinality.Many)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var capabilityType = new CapabilityType(capabilityTypeId, name, cardinality);
        AddCapabilityType(capabilityType);
        return capabilityType;
    }

    public CapabilityType UpdateCapabilityType(
        string capabilityTypeId,
        string name,
        CapabilityCardinality cardinality)
    {
        var capabilityType = FindCapabilityType(capabilityTypeId);
        capabilityType.Update(name, cardinality);
        return capabilityType;
    }

    internal void AddCapabilityType(CapabilityType capabilityType)
    {
        if (_capabilityTypes.Any(item => item.Id == capabilityType.Id))
        {
            throw new InvalidOperationException(
                $"Capability type '{capabilityType.Id}' already exists in architecture '{Id}'.");
        }

        _capabilityTypes.Add(capabilityType);
    }

    /// <summary>Restores a persisted capability type. Persistence hydration only.</summary>
    public void RestoreCapabilityType(CapabilityType capabilityType)
    {
        ArgumentNullException.ThrowIfNull(capabilityType);
        AddCapabilityType(capabilityType);
    }

    private static void ValidateComponentTypeInput(
        string name, string kind, string? filePathTemplate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        if (filePathTemplate is not null) ArgumentException.ThrowIfNullOrWhiteSpace(filePathTemplate);
    }

    private static string ParseOrConcrete(string? kind) =>
        string.IsNullOrWhiteSpace(kind) ? "concrete" : kind;

    private ComponentTypeKey? ResolveBaseComponentType(string? baseComponentTypeKey)
    {
        if (string.IsNullOrWhiteSpace(baseComponentTypeKey)) return null;
        var baseComponentType = ComponentTypeKey.Parse(baseComponentTypeKey, nameof(baseComponentTypeKey));
        _ = FindBaseComponentType(baseComponentType);
        return baseComponentType;
    }

    private ComponentType FindBaseComponentType(ComponentTypeKey componentTypeKey)
    {
        if (componentTypeKey.ArchitectureId != Id)
        {
            throw new KeyNotFoundException(
                $"Base component type architecture '{componentTypeKey.ArchitectureId}' is outside architecture '{Id}'.");
        }
        var layer = FindLayer(componentTypeKey.LayerId);
        return layer.FindComponentType(componentTypeKey.ComponentTypeId);
    }

    private void EnsureNoInheritanceCycle(
        ComponentTypeKey self, ComponentTypeKey? baseComponentType, string selfOrDescendantMessage)
    {
        var candidate = baseComponentType;
        var visited = new HashSet<ComponentTypeKey>();
        while (candidate is not null)
        {
            if (candidate == self) throw new InvalidOperationException(selfOrDescendantMessage);
            if (!visited.Add(candidate))
            {
                throw new InvalidOperationException("The component type inheritance chain contains a cycle.");
            }

            candidate = FindBaseComponentType(candidate).BaseComponentType;
        }
    }

    /// <summary>Removes an empty layer that no other layer depends on.</summary>
    public void RemoveLayer(string layerId)
    {
        var layer = FindLayer(layerId);
        if (layer.ComponentTypes.Count > 0)
        {
            throw new InvalidOperationException(
                $"Layer '{layerId}' still has component types and cannot be removed.");
        }

        if (_layers.Any(other => other.Dependencies.Contains(layerId, StringComparer.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Layer '{layerId}' is a dependency of another layer and cannot be removed.");
        }

        _layers.Remove(layer);
    }

    /// <summary>Removes a component type that has no components and no derived types.</summary>
    public void RemoveComponentType(string layerId, string componentTypeId)
    {
        var layer = FindLayer(layerId);
        var componentType = layer.FindComponentType(componentTypeId);
        if (componentType.Components.Count > 0)
        {
            throw new InvalidOperationException(
                $"Component type '{componentTypeId}' still has components and cannot be removed.");
        }

        if (_layers.SelectMany(item => item.ComponentTypes).Any(type =>
            type.BaseComponentType is { } baseKey
            && baseKey.LayerId == layerId
            && baseKey.ComponentTypeId == componentTypeId))
        {
            throw new InvalidOperationException(
                $"Component type '{componentTypeId}' is the base of another type and cannot be removed.");
        }

        layer.RemoveComponentType(componentTypeId);
    }

    public void Validate()
    {
        if (_layers.Select(layer => layer.Id).Distinct(StringComparer.Ordinal).Count()
            != _layers.Count)
        {
            throw new InvalidOperationException($"Layer ids are not unique in architecture '{Id}'.");
        }

        foreach (var kind in new[] { LayerKind.Bottom, LayerKind.Top })
        {
            if (_layers.Count(layer => layer.Kind == kind) > 1)
            {
                throw new InvalidOperationException(
                    $"Architecture '{Id}' can contain at most one {kind.ToDisplay()} layer.");
            }
        }

        foreach (var layer in _layers)
        {
            ValidateLayerDependencies(layer.Id, layer.Kind, layer.Dependencies);
        }

        foreach (var layer in _layers)
        {
            layer.Validate(Id);
        }

        foreach (var capabilityType in _capabilityTypes)
        {
            capabilityType.ValidateSlots();
        }
    }
}

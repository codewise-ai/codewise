using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

public sealed class Layer(string id, string name, LayerKind kind = LayerKind.Regular) : DomainEntity(id, name)
{
    private readonly List<string> _dependencies = [];
    private readonly List<ComponentType> _componentTypes = [];

    public LayerKind Kind { get; private set; } = kind;
    public IReadOnlyList<string> Dependencies => _dependencies;
    public IReadOnlyList<ComponentType> ComponentTypes => _componentTypes;

    public ComponentType FindComponentType(string componentTypeId) =>
        _componentTypes.SingleOrDefault(item => item.Id == componentTypeId)
        ?? throw new KeyNotFoundException(
            $"Component type in layer '{Id}' '{componentTypeId}' was not found.");

    internal void EnsureComponentTypeIdAvailable(string componentTypeId)
    {
        if (_componentTypes.Any(item => item.Id == componentTypeId))
        {
            throw new InvalidOperationException(
                $"Component type '{componentTypeId}' already exists in layer '{Id}'.");
        }
    }

    internal void Update(string name, LayerKind kind, IReadOnlyList<string> dependencies)
    {
        Rename(name);
        Kind = kind;
        _dependencies.Clear();
        _dependencies.AddRange(dependencies);
    }

    internal void AddDependency(string dependency) => _dependencies.Add(dependency);

    internal void RemoveDependency(string dependency) =>
        _dependencies.RemoveAll(item => item == dependency);

    internal void RemoveComponentType(string componentTypeId) =>
        _componentTypes.RemoveAll(item => item.Id == componentTypeId);

    internal void AddComponentType(ComponentType componentType)
    {
        EnsureComponentTypeIdAvailable(componentType.Id);
        _componentTypes.Add(componentType);
    }

    internal void Validate(string moduleId)
    {
        if (_componentTypes.Select(type => type.Id).Distinct(StringComparer.Ordinal).Count()
            != _componentTypes.Count)
        {
            throw new InvalidOperationException($"Component type ids are not unique in layer '{Id}'.");
        }

        foreach (var componentType in _componentTypes)
        {
            componentType.Validate(moduleId);
        }
    }
}

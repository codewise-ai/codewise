namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class LayerDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Kind { get; init; } = string.Empty;
    public List<string> Dependencies { get; init; } = [];
    public List<ComponentTypeDocument> ComponentTypes { get; init; } = [];

    public Layer ToDomain()
    {
        var layer = new Layer(Id, Name, LayerKinds.Parse(Kind));
        foreach (var dependency in Dependencies)
        {
            layer.AddDependency(dependency);
        }

        foreach (var componentTypeDocument in ComponentTypes)
        {
            layer.AddComponentType(componentTypeDocument.ToDomain());
        }

        return layer;
    }

    public static LayerDocument FromDomain(Layer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        return new LayerDocument
        {
            Id = layer.Id,
            Name = layer.Name,
            Kind = layer.Kind.ToWire(),
            Dependencies = layer.Dependencies.ToList(),
            ComponentTypes = layer.ComponentTypes.Select(ComponentTypeDocument.FromDomain).ToList()
        };
    }
}

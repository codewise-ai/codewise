
namespace Codewise.Application.SoftwareArchitecture.Contracts;

public sealed record LayerDetails(
    string ArchitectureId,
    string ArchitectureName,
    string LayerId,
    string Name,
    string Kind,
    IReadOnlyList<LayerDependency> Dependencies,
    IReadOnlyList<LayerDependency> EffectiveDependencies);

internal static class LayerDetailsMapper
{
    public static LayerDetails ToDetails(Architecture architecture, Layer layer)
    {
        var dependencies = layer.Dependencies
            .Select(id => LayerDependencyMapper.From(architecture.FindLayer(id)))
            .ToArray();
        var effectiveDependencies = architecture.EffectiveLayerDependencies(layer.Id)
            .Select(LayerDependencyMapper.From)
            .ToArray();

        return new LayerDetails(
            architecture.Id,
            architecture.Name,
            layer.Id,
            layer.Name,
            layer.Kind.ToWire(),
            dependencies,
            effectiveDependencies);
    }
}


namespace Codewise.Application.SoftwareArchitecture.Contracts;

public sealed record LayerDependency(string Id, string Name, string Kind);

internal static class LayerDependencyMapper
{
    public static LayerDependency From(Layer layer) =>
        new(layer.Id, layer.Name, layer.Kind.ToWire());
}

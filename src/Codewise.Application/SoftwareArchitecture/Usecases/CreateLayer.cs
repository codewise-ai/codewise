
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateLayerRequest(
    string ArchitectureId,
    string LayerId,
    string Name,
    string? Kind);

/// <summary>Creates a layer inside a architecture. The aggregate owns the Bottom/Top rule.</summary>
public sealed class CreateLayer(IArchitectureRepository architectures)
{
    public LayerDetails Execute(CreateLayerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var layer = new Layer(
            request.LayerId,
            request.Name,
            LayerKinds.ParseOrRegular(request.Kind, nameof(request.Kind)));
        architecture.AddLayer(layer);
        architectures.Save(architecture);
        return LayerDetailsMapper.ToDetails(architecture, layer);
    }
}

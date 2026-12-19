
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetLayerRequest(string ArchitectureId, string LayerId);

public sealed class GetLayer(IArchitectureRepository architectures)
{
    public LayerDetails Execute(GetLayerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        return LayerDetailsMapper.ToDetails(architecture, architecture.FindLayer(request.LayerId));
    }
}

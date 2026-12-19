
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateLayerRequest(
    string ArchitectureId,
    string LayerId,
    string Name,
    string? Kind,
    IReadOnlyList<string>? Dependencies = null);

public sealed class UpdateLayer(IArchitectureRepository architectures)
{
    public LayerDetails Execute(UpdateLayerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        architecture.UpdateLayer(
            request.LayerId,
            request.Name,
            LayerKinds.ParseOrRegular(request.Kind, nameof(request.Kind)),
            request.Dependencies ?? []);
        architectures.Save(architecture);
        return LayerDetailsMapper.ToDetails(architecture, architecture.FindLayer(request.LayerId));
    }
}

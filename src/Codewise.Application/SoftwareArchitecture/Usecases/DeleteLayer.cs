namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record DeleteLayerRequest(string ArchitectureId, string LayerId);

/// <summary>Removes an empty layer from an architecture.</summary>
public sealed class DeleteLayer(IArchitectureRepository architectures)
{
    public void Execute(DeleteLayerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        architecture.RemoveLayer(request.LayerId);
        architectures.Save(architecture);
    }
}
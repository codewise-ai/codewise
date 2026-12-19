namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record DeleteComponentTypeRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId);

/// <summary>Removes a component type that has no components and no derived types.</summary>
public sealed class DeleteComponentType(IArchitectureRepository architectures)
{
    public void Execute(DeleteComponentTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        architecture.RemoveComponentType(request.LayerId, request.ComponentTypeId);
        architectures.Save(architecture);
    }
}
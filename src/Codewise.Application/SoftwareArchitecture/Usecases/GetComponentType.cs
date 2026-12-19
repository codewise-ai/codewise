
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetComponentTypeRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId);

/// <summary>Reads an existing component type's declared and effective metadata.</summary>
public sealed class GetComponentType(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specificationStorage)
{
    public ComponentTypeDetails Execute(GetComponentTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var componentType = architecture.FindComponentType(request.LayerId, request.ComponentTypeId);
        return ComponentTypeDetailsMapper.ToDetails(
            architecture, request.LayerId, componentType, specificationStorage);
    }
}

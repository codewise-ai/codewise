
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetComponentTypeSampleRequest(ComponentTypeKey Key);

public sealed record ComponentTypeSampleContent(string Content, string Sha256);

/// <summary>
/// Reads the local sample guide of one component type. Samples are never inherited, so an
/// ancestor sample does not satisfy the lookup.
/// </summary>
public sealed class GetComponentTypeSample(
    IArchitectureRepository architectures,
    IComponentTypeSampleStore samples)
{
    public ComponentTypeSampleContent? Execute(GetComponentTypeSampleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, request.Key);
        architecture.FindComponentType(request.Key.LayerId, request.Key.ComponentTypeId);

        if (!samples.Exists(request.Key))
        {
            return null;
        }

        var asset = samples.Read(request.Key);
        return new ComponentTypeSampleContent(asset.Content, asset.Sha256);
    }
}

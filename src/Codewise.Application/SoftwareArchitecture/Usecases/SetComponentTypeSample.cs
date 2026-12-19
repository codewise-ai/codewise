
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record SetComponentTypeSampleRequest(
    ComponentTypeKey Key,
    SpecificationUpdate Update);

/// <summary>
/// Writes the local sample guide of one component type. The sample is plain text: it is not
/// validated as Scriban and does not change the type's completion state.
/// </summary>
public sealed class SetComponentTypeSample(
    IArchitectureRepository architectures,
    IComponentTypeSampleStore samples)
{
    public string Execute(SetComponentTypeSampleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, request.Key);
        architecture.FindComponentType(request.Key.LayerId, request.Key.ComponentTypeId);

        SpecificationAsset asset;
        if (samples.Exists(request.Key))
        {
            asset = samples.Update(request.Key, request.Update);
        }
        else
        {
            if (request.Update.ExpectedSha256 is not null)
            {
                throw new SpecificationAssetConflictException(request.Key.ToString());
            }

            asset = samples.Create(request.Key, request.Update.Content);
        }

        return asset.Sha256;
    }
}

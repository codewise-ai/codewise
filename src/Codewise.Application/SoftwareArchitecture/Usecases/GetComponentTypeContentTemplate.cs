
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetComponentTypeContentTemplateRequest(ComponentTypeKey Key);

public sealed record ComponentTypeContentTemplateContent(string Content, string Sha256);

public sealed class GetComponentTypeContentTemplate(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specifications)
{
    public ComponentTypeContentTemplateContent? Execute(GetComponentTypeContentTemplateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, request.Key);
        var hierarchy = architecture.GetComponentTypeHierarchy(
            request.Key.LayerId, request.Key.ComponentTypeId);
        var asset = specifications.FindComponentTypeTemplate(
            hierarchy.Select(architecture.GetComponentTypeKey).ToArray());
        return asset is null ? null : new ComponentTypeContentTemplateContent(asset.Content, asset.Sha256);
    }
}

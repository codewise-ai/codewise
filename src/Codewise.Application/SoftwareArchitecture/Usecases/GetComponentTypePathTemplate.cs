
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetComponentTypePathTemplateRequest(ComponentTypeKey Key);

public sealed record ComponentTypePathTemplateContent(string Content, string Sha256);

public sealed class GetComponentTypePathTemplate(
    IArchitectureRepository architectures,
    IContentHash contentHash)
{
    public ComponentTypePathTemplateContent? Execute(GetComponentTypePathTemplateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, request.Key);
        var hierarchy = architecture.GetComponentTypeHierarchy(
            request.Key.LayerId, request.Key.ComponentTypeId);
        var template = hierarchy[0].EffectiveFilePathTemplate(hierarchy);
        return string.IsNullOrWhiteSpace(template)
            ? null
            : new ComponentTypePathTemplateContent(template, contentHash.ComputeSha256(template));
    }
}

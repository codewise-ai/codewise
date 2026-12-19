
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record SetComponentTypePathTemplateRequest(
    ComponentTypeKey Key,
    SpecificationUpdate Update);

public sealed class SetComponentTypePathTemplate(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specifications,
    ITemplateValidator templateValidator,
    IContentHash contentHash)
{
    public string Execute(SetComponentTypePathTemplateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Update.Content))
        {
            throw new ArgumentException("A path template cannot be empty.");
        }

        var errors = templateValidator.Validate(request.Update.Content);
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors));
        }

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, request.Key);
        var hierarchy = architecture.GetComponentTypeHierarchy(
            request.Key.LayerId, request.Key.ComponentTypeId);
        var current = hierarchy[0].EffectiveFilePathTemplate(hierarchy);
        if (request.Update.ExpectedSha256 is not null
            && !string.Equals(
                contentHash.ComputeSha256(current ?? string.Empty),
                request.Update.ExpectedSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new SpecificationAssetConflictException(request.Key.ToString());
        }

        architecture.UpdateComponentTypePathTemplate(
            request.Key.LayerId, request.Key.ComponentTypeId, request.Update.Content);
        architecture.SetComponentTypeIncomplete(
            request.Key.LayerId,
            request.Key.ComponentTypeId,
            !ComponentTypeCompletionEvaluator.Evaluate(
                architecture, request.Key.LayerId, request.Key.ComponentTypeId, specifications));
        architectures.Save(architecture);
        return contentHash.ComputeSha256(request.Update.Content);
    }
}

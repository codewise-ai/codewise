
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record SetComponentTypeContentTemplateRequest(
    ComponentTypeKey Key,
    SpecificationUpdate Update);

public sealed class SetComponentTypeContentTemplate(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specifications,
    ITemplateValidator templateValidator)
{
    public string Execute(SetComponentTypeContentTemplateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = templateValidator.Validate(request.Update.Content);
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors));
        }

        var asset = request.Update.ExpectedSha256 is null
            ? CreateLocal(request.Key, request.Update.Content)
            : UpdateLocal(request.Key, request.Update);
        UpdateCompletion(request.Key);
        return asset.Sha256;
    }

    private SpecificationAsset CreateLocal(ComponentTypeKey key, string content) =>
        specifications.CreateComponentTypeTemplate(key, content);

    private SpecificationAsset UpdateLocal(ComponentTypeKey key, SpecificationUpdate update)
    {
        if (specifications.ComponentTypeTemplateExists(key))
        {
            return specifications.UpdateComponentTypeTemplate(key, update);
        }

        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, key);
        var inherited = specifications.FindComponentTypeTemplate(
            architecture.GetComponentTypeHierarchy(key.LayerId, key.ComponentTypeId)
                .Select(architecture.GetComponentTypeKey)
                .ToArray());
        if (inherited is null
            || !string.Equals(inherited.Sha256, update.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new SpecificationAssetConflictException(key.ToString());
        }

        return specifications.CreateComponentTypeTemplate(key, update.Content);
    }

    private void UpdateCompletion(ComponentTypeKey key)
    {
        var architecture = ArchitectureByComponentTypeKey.Resolve(architectures, key);
        architecture.SetComponentTypeIncomplete(
            key.LayerId,
            key.ComponentTypeId,
            !ComponentTypeCompletionEvaluator.Evaluate(
                architecture, key.LayerId, key.ComponentTypeId, specifications));
        architectures.Save(architecture);
    }
}

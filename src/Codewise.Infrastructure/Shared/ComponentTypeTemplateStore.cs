using Codewise.Application.Shared.Ports;

namespace Codewise.Infrastructure.Shared;

/// <summary>
/// Stores component-type content templates under the storage root, addressed by component type
/// identity. This adapter owns the file name and folder layout, so callers never see or build
/// storage paths.
/// </summary>
public sealed class ComponentTypeTemplateStore : IComponentTypeTemplateStore
{
    private readonly AssetFileStore _files;

    public ComponentTypeTemplateStore(string projectDirectory)
        : this(projectDirectory, Path.Combine(projectDirectory, "specifications"))
    {
    }

    public ComponentTypeTemplateStore(string projectDirectory, string specificationsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(specificationsDirectory);
        _files = new AssetFileStore(specificationsDirectory);
    }

    public bool ComponentTypeTemplateExists(ComponentTypeKey componentType) =>
        _files.Exists(ToComponentTypeTemplatePath(componentType));

    public SpecificationAsset ReadComponentTypeTemplate(ComponentTypeKey componentType) =>
        _files.Read(ToComponentTypeTemplatePath(componentType), componentType.ToString());

    public SpecificationAsset CreateComponentTypeTemplate(ComponentTypeKey componentType, string content) =>
        _files.Create(ToComponentTypeTemplatePath(componentType), content, componentType.ToString());

    public SpecificationAsset UpdateComponentTypeTemplate(
        ComponentTypeKey componentType, SpecificationUpdate update) =>
        _files.Update(
            ToComponentTypeTemplatePath(componentType),
            update.Content,
            update.ExpectedSha256
                ?? throw new ArgumentException("An update requires an expected hash.", nameof(update)),
            componentType.ToString());

    public void DeleteComponentTypeTemplate(ComponentTypeKey componentType) =>
        _files.Delete(ToComponentTypeTemplatePath(componentType));

    public SpecificationAsset? FindComponentTypeTemplate(IReadOnlyList<ComponentTypeKey> hierarchy)
    {
        foreach (var componentType in hierarchy)
        {
            if (!ComponentTypeTemplateExists(componentType))
            {
                continue;
            }

            return ReadComponentTypeTemplate(componentType);
        }

        return null;
    }

    private static string ToComponentTypeTemplatePath(ComponentTypeKey componentType) =>
        $"{componentType}/template.scriban";
}

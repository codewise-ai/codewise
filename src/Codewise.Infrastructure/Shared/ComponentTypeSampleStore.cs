using Codewise.Application.Shared.Ports;

namespace Codewise.Infrastructure.Shared;

/// <summary>
/// Stores the optional component-type sample guide under the storage root, addressed by component
/// type identity. Samples are plain text and live beside the content template, but they are never
/// inherited and never participate in rendering.
/// </summary>
public sealed class ComponentTypeSampleStore : IComponentTypeSampleStore
{
    private readonly AssetFileStore _files;

    public ComponentTypeSampleStore(string projectDirectory)
        : this(projectDirectory, Path.Combine(projectDirectory, "specifications"))
    {
    }

    public ComponentTypeSampleStore(string projectDirectory, string specificationsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(specificationsDirectory);
        _files = new AssetFileStore(specificationsDirectory);
    }

    public bool Exists(ComponentTypeKey componentType) =>
        _files.Exists(ToSamplePath(componentType));

    public SpecificationAsset Read(ComponentTypeKey componentType) =>
        _files.Read(ToSamplePath(componentType), componentType.ToString());

    public SpecificationAsset Create(ComponentTypeKey componentType, string content) =>
        _files.Create(ToSamplePath(componentType), content, componentType.ToString());

    public SpecificationAsset Update(ComponentTypeKey componentType, SpecificationUpdate update) =>
        _files.Update(
            ToSamplePath(componentType),
            update.Content,
            update.ExpectedSha256
                ?? throw new ArgumentException("An update requires an expected hash.", nameof(update)),
            componentType.ToString());

    public void Delete(ComponentTypeKey componentType) =>
        _files.Delete(ToSamplePath(componentType));

    private static string ToSamplePath(ComponentTypeKey componentType) =>
        $"{componentType}/sample.txt";
}

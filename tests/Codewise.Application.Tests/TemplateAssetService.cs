
namespace Codewise.Application.Tests;

/// <summary>
/// Test-only composition of the per-asset component-type use cases. Keeps the existing test
/// call sites readable while production transports depend on the individual use cases.
/// </summary>
internal sealed class TemplateAssetService
{
    private readonly GetComponentTypeContext _context;
    private readonly PreviewComponent _preview;
    private readonly GetComponentTypeContentTemplate _getContentTemplate;
    private readonly SetComponentTypeContentTemplate _setContentTemplate;
    private readonly SetComponentTypePathTemplate _setPathTemplate;

    public TemplateAssetService(
        IModuleRepository modules,
        IArchitectureRepository architectures,
        IComponentTypeTemplateStore storage,
        IComponentTemplateRenderer renderer,
        ITemplateValidator templateValidator,
        IContentHash contentHash)
    {
        _context = new GetComponentTypeContext(architectures, storage);
        _preview = new PreviewComponent(
            modules, new YamlPlaceholderValueFormat(), new PlaceholderValueBinder(), renderer);
        _getContentTemplate = new GetComponentTypeContentTemplate(architectures, storage);
        _setContentTemplate = new SetComponentTypeContentTemplate(
            architectures, storage, templateValidator);
        _setPathTemplate = new SetComponentTypePathTemplate(
            architectures, storage, templateValidator, contentHash);
    }

    public ComponentTypeContext GetComponentTypeContext(
        string moduleId, string layerId, string componentTypeId) =>
        _context.Execute(new GetComponentTypeContextRequest(moduleId, layerId, componentTypeId));

    public TemplateRenderResult RenderComponentTemplate(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId,
        string componentName,
        IReadOnlyDictionary<string, string> placeholderValues,
        bool allowExistingFile = false,
        string? boundaryId = null) =>
        _preview.Execute(new PreviewComponentRequest(
            moduleId, layerId, componentTypeId, componentId, componentName,
            placeholderValues, allowExistingFile, boundaryId));

    public SpecificationAsset ReadComponentTypeTemplate(
        string moduleId, string layerId, string componentTypeId)
    {
        var asset = _getContentTemplate.Execute(new GetComponentTypeContentTemplateRequest(
                ComponentTypeKey.Create(moduleId, layerId, componentTypeId)))
            ?? throw new SpecificationAssetNotFoundException(componentTypeId);
        return new SpecificationAsset(asset.Content, asset.Sha256);
    }

    public SpecificationWriteResult CreateComponentTypeTemplate(
        string moduleId, string layerId, string componentTypeId, string content) =>
        Write(moduleId, layerId, componentTypeId, content, expectedSha256: null);

    public SpecificationWriteResult UpdateComponentTypeTemplate(
        string moduleId,
        string layerId,
        string componentTypeId,
        string content,
        string expectedSha256) =>
        Write(moduleId, layerId, componentTypeId, content, expectedSha256);

    public SpecificationWriteResult UpdateComponentTypePathTemplate(
        string moduleId, string layerId, string componentTypeId, string content)
    {
        try
        {
            var sha256 = _setPathTemplate.Execute(new SetComponentTypePathTemplateRequest(
                ComponentTypeKey.Create(moduleId, layerId, componentTypeId), new SpecificationUpdate(content, null)));
            return new SpecificationWriteResult(
                true, new SpecificationAsset(content, sha256), []);
        }
        catch (ArgumentException exception)
        {
            return new SpecificationWriteResult(false, null, [exception.Message]);
        }
    }

    private SpecificationWriteResult Write(
        string moduleId,
        string layerId,
        string componentTypeId,
        string content,
        string? expectedSha256)
    {
        try
        {
            var sha256 = _setContentTemplate.Execute(new SetComponentTypeContentTemplateRequest(
                ComponentTypeKey.Create(moduleId, layerId, componentTypeId), new SpecificationUpdate(content, expectedSha256)));
            return new SpecificationWriteResult(
                true, new SpecificationAsset(content, sha256), []);
        }
        catch (ArgumentException exception)
        {
            return new SpecificationWriteResult(false, null, [exception.Message]);
        }
    }
}

internal sealed record SpecificationWriteResult(
    bool IsValid,
    SpecificationAsset? Asset,
    IReadOnlyList<string> Errors);

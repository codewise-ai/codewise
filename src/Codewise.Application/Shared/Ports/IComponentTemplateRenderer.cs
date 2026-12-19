namespace Codewise.Application.Shared.Ports;

public interface IComponentTemplateRenderer
{
    TemplateRenderResult RenderComponentTemplate(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId,
        string componentName,
        IReadOnlyDictionary<string, object?> placeholderValues,
        bool allowExistingFile = false,
        string? boundaryBindingId = null);
}

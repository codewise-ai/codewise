using BoundaryBindingEntity = Codewise.Model.ArchitectureModel.BoundaryBinding;

namespace Codewise.Application.Development.Contracts;

public sealed record ComponentDetails(
    string ModuleId,
    string ModuleName,
    string LayerId,
    string LayerName,
    string ComponentTypeId,
    string ComponentTypeName,
    string ComponentId,
    string Name,
    string BoundaryId,
    string BoundaryName,
    string BoundaryTargetId,
    string? SourcePath,
    string? SourceSha256,
    IReadOnlyList<ComponentPlaceholderValueDetails> PlaceholderValues);

internal static class ComponentDetailsMapper
{
    public static ComponentDetails ToDetails(
        Module module,
        string layerId,
        string componentTypeId,
        Component component,
        BoundaryBindingEntity binding)
    {
        var layer = module.FindLayer(layerId);
        var componentType = layer.FindComponentType(componentTypeId);
        return new ComponentDetails(
            module.Id,
            module.Name,
            layer.Id,
            layer.Name,
            componentType.Id,
            componentType.Name,
            component.Id,
            component.Name,
            binding.Id,
            binding.Name,
            binding.TargetBoundaryId,
            component.SourceFile?.RelativePath,
            component.SourceFile?.Sha256,
            component.PlaceholderValues
                .Select(ComponentPlaceholderValueDetailsMapper.From)
                .ToArray());
    }
}

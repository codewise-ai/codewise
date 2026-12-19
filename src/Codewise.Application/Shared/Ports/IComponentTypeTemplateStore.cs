
namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Stores component-type content templates by model identity; the adapter owns the file name,
/// folder layout, and lookup order along the inheritance chain. Callers never see or build
/// storage paths.
/// </summary>
public interface IComponentTypeTemplateStore
{
    bool ComponentTypeTemplateExists(ComponentTypeKey componentType);
    SpecificationAsset ReadComponentTypeTemplate(ComponentTypeKey componentType);
    SpecificationAsset CreateComponentTypeTemplate(ComponentTypeKey componentType, string content);
    SpecificationAsset UpdateComponentTypeTemplate(ComponentTypeKey componentType, SpecificationUpdate update);
    void DeleteComponentTypeTemplate(ComponentTypeKey componentType);
    SpecificationAsset? FindComponentTypeTemplate(IReadOnlyList<ComponentTypeKey> hierarchy);
}

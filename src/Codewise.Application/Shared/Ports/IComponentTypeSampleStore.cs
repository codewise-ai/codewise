
namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Stores the optional sample guide of a component type by model identity; the adapter owns the
/// file name and folder layout. Samples are local to their type and are never inherited.
/// </summary>
public interface IComponentTypeSampleStore
{
    bool Exists(ComponentTypeKey componentType);
    SpecificationAsset Read(ComponentTypeKey componentType);
    SpecificationAsset Create(ComponentTypeKey componentType, string content);
    SpecificationAsset Update(ComponentTypeKey componentType, SpecificationUpdate update);
    void Delete(ComponentTypeKey componentType);
}

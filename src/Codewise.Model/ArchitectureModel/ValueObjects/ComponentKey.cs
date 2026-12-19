using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Identity of a component inside a module. A component is owned by exactly one component type,
/// so its id is unique within that type; two types may use the same component id.
/// </summary>
public sealed record ComponentKey
{
    private ComponentKey(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId)
    {
        ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;
        LayerId = IdentifierSegment.Create(layerId, nameof(layerId)).Value;
        ComponentTypeId = IdentifierSegment.Create(componentTypeId, nameof(componentTypeId)).Value;
        ComponentId = IdentifierSegment.Create(componentId, nameof(componentId)).Value;
    }

    public string ModuleId { get; }
    public string LayerId { get; }
    public string ComponentTypeId { get; }
    public string ComponentId { get; }

    public ComponentTypeKey ComponentType =>
        ComponentTypeKey.Create(ModuleId, LayerId, ComponentTypeId);

    public static ComponentKey Create(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId) =>
        new(moduleId, layerId, componentTypeId, componentId);

    public string ToStorageKey(ComponentTypeKey componentType) =>
        $"{componentType.ToStorageKey()}/@COMPONENTS/{ComponentId}";

    public string ToStorageKey() => ToStorageKey(ComponentType);
}

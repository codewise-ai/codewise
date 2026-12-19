using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a layer inside a module.</summary>
public sealed record LayerKey
{
    private LayerKey(string moduleId, string layerId)
    {
        ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;
        LayerId = IdentifierSegment.Create(layerId, nameof(layerId)).Value;
    }

    public string ModuleId { get; }
    public string LayerId { get; }

    public static LayerKey Create(string moduleId, string layerId) => new(moduleId, layerId);

    public string ToStorageKey() => $"@MODULES/{ModuleId}/@LAYERS/{LayerId}";
}

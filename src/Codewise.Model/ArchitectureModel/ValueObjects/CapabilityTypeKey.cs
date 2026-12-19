using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a capability type inside a module.</summary>
public sealed record CapabilityTypeKey
{
    private CapabilityTypeKey(string moduleId, string capabilityTypeId)
    {
        ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;
        CapabilityTypeId = IdentifierSegment.Create(capabilityTypeId, nameof(capabilityTypeId)).Value;
    }

    public string ModuleId { get; }
    public string CapabilityTypeId { get; }

    public static CapabilityTypeKey Create(string moduleId, string capabilityTypeId) =>
        new(moduleId, capabilityTypeId);

    public string ToStorageKey() =>
        $"@MODULES/{ModuleId}/@CAPABILITYTYPES/{CapabilityTypeId}";
}

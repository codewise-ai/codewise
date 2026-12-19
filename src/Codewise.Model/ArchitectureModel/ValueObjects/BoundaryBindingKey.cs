using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a module-local boundary binding.</summary>
public sealed record BoundaryBindingKey
{
    private BoundaryBindingKey(string moduleId, string bindingId)
    {
        ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;
        BindingId = IdentifierSegment.Create(bindingId, nameof(bindingId)).Value;
    }

    public string ModuleId { get; }
    public string BindingId { get; }

    public static BoundaryBindingKey Create(string moduleId, string bindingId) =>
        new(moduleId, bindingId);

    public string ToStorageKey() => $"@MODULES/{ModuleId}/@BOUNDARIES/{BindingId}";
}

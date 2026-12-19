using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a module.</summary>
public sealed record ModuleKey
{
    private ModuleKey(string moduleId) =>
        ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;

    public string ModuleId { get; }

    public static ModuleKey Create(string moduleId) => new(moduleId);

    public string ToStorageKey() => $"@MODULES/{ModuleId}";
}

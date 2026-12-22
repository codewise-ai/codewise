using Codewise.Application.SoftwareArchitecture.Contracts;

namespace Codewise.Cli.Shared.Authoring;

/// <summary>
/// The declarative input of <c>apply_architecture</c>: one document for the reusable
/// structure. Layers, component types and capability types are upserted by id; nothing
/// is deleted.
/// </summary>
public sealed record ApplyArchitectureRequest(
    string ArchitectureId,
    string Name,
    IReadOnlyList<ApplyLayer>? Layers = null,
    IReadOnlyList<ApplyComponentType>? ComponentTypes = null,
    IReadOnlyList<ApplyCapabilityType>? CapabilityTypes = null,
    bool DryRun = false);

public sealed record ApplyLayer(
    string Id,
    string Name,
    string? Kind = null,
    IReadOnlyList<string>? Dependencies = null);

public sealed record ApplyComponentType(
    string LayerId,
    string Id,
    string Name,
    string? Kind = null,
    string? FilePathTemplate = null,
    string? ContentTemplate = null,
    string? BaseComponentTypeKey = null,
    IReadOnlyList<DeclaredPlaceholder>? Placeholders = null,
    bool? RequiresTemplate = null);

public sealed record ApplyCapabilityType(
    string Id,
    string Name,
    IReadOnlyList<ApplyCapabilitySlot>? Slots = null,
    string? Cardinality = null);

public sealed record ApplyCapabilitySlot(
    string Id,
    bool Optional = false,
    string? ComponentTypeKey = null,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

/// <summary>
/// The declarative input of <c>apply_system_design</c>: boundaries, modules, components
/// and capabilities in dependency order. Nothing is deleted.
/// </summary>
public sealed record ApplySystemDesignRequest(
    IReadOnlyList<ApplyBoundary>? Boundaries = null,
    IReadOnlyList<ApplyModule>? Modules = null,
    IReadOnlyList<ApplyComponent>? Components = null,
    IReadOnlyList<ApplyCapability>? Capabilities = null,
    bool DryRun = false);

public sealed record ApplyBoundary(
    string Id,
    string Name,
    string? ParentBoundaryId = null,
    IReadOnlyList<string>? Dependencies = null);

public sealed record ApplyModule(
    string Id,
    string Name,
    string? ArchitectureId = null,
    IReadOnlyList<ApplyBoundaryBinding>? Boundaries = null,
    string? RootPath = null);

public sealed record ApplyBoundaryBinding(
    string Id,
    string Name,
    string TargetBoundaryId);

public sealed record ApplyComponent(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string Name,
    string BoundaryId,
    string SourcePath,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

public sealed record ApplyCapability(
    string ModuleId,
    string CapabilityTypeId,
    string CapabilityId,
    string Name,
    IReadOnlyList<ApplyCapabilityComponent>? Components = null);

public sealed record ApplyCapabilityComponent(
    string SlotId,
    string ComponentId,
    string LayerId,
    string BoundaryId);

public sealed record ApplyAction(string Kind, string Key, string Action);

public sealed record ApplyError(string Path, string Message);

public sealed record ApplyResult(
    bool DryRun,
    bool Ok,
    IReadOnlyList<ApplyAction> Actions,
    IReadOnlyList<ApplyError> Errors)
{
    public static ApplyResult Fail(
        bool dryRun,
        string path,
        string message,
        IReadOnlyList<ApplyAction> actions) =>
        new(dryRun, false, actions, [new ApplyError(path, message)]);
}

/// <summary>Carries the document location of a failed step without losing the cause.</summary>
public sealed class ApplyStepException(string path, Exception innerException)
    : Exception(innerException.Message, innerException)
{
    public string Path { get; } = path;
}

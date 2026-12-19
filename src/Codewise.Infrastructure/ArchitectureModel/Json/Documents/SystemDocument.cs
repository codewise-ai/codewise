using System.Text.Json;

namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The persisted system document: the modules, their components and their capabilities.
/// The structure they are built on lives in <c>architectures.json</c>.
/// </summary>
public sealed class SystemDocument
{
    public const int CurrentSchemaVersion = 4;

    public int SchemaVersion { get; init; }
    public List<ModuleDocument> Modules { get; init; } = [];

    /// <summary>
    /// Legacy feature field written by schema v1. Accepted for reading old documents,
    /// never written; features were removed from the model.
    /// </summary>
    public JsonElement? Features { get; init; }

    public IReadOnlyList<Module> ToDomain(IReadOnlyDictionary<string, Architecture> architectures)
    {
        EnsureSupportedSchema();
        return Modules
            .Select(moduleDocument => moduleDocument.ToDomain(architectures))
            .ToArray();
    }

    public void EnsureSupportedSchema()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported system schema version {SchemaVersion}; "
                + $"expected {CurrentSchemaVersion}.");
        }
    }

    public static SystemDocument FromDomain(IReadOnlyList<Module> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        return new SystemDocument
        {
            SchemaVersion = CurrentSchemaVersion,
            Modules = modules.Select(ModuleDocument.FromDomain).ToList()
        };
    }
}

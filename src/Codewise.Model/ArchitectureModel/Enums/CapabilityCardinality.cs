namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// How many capabilities of a capability type may exist in a module scope.
/// </summary>
public enum CapabilityCardinality
{
    /// <summary>No structural limit.</summary>
    Many,

    /// <summary>At most one capability per module-local boundary binding.</summary>
    OnePerBoundary,

    /// <summary>At most one capability in a layer of the module.</summary>
    OnePerLayer,

    /// <summary>At most one capability in the module.</summary>
    OnePerModule
}

public static class CapabilityCardinalities
{
    public const string ManyValue = "many";
    public const string OnePerBoundaryValue = "one-per-boundary";
    public const string OnePerLayerValue = "one-per-layer";
    public const string OnePerModuleValue = "one-per-module";

    public static CapabilityCardinality Parse(string? value, string? parameterName = null) =>
        value?.Trim().ToLowerInvariant() switch
        {
            ManyValue => CapabilityCardinality.Many,
            OnePerBoundaryValue => CapabilityCardinality.OnePerBoundary,
            OnePerLayerValue => CapabilityCardinality.OnePerLayer,
            OnePerModuleValue => CapabilityCardinality.OnePerModule,
            _ => throw new ArgumentException(
                $"Capability cardinality '{value}' must be one of: {ManyValue}, "
                + $"{OnePerBoundaryValue}, {OnePerLayerValue}, {OnePerModuleValue}.",
                parameterName)
        };

    public static CapabilityCardinality ParseOrMany(string? value, string? parameterName = null) =>
        string.IsNullOrWhiteSpace(value) ? CapabilityCardinality.Many : Parse(value, parameterName);

    public static string ToWire(this CapabilityCardinality cardinality) => cardinality switch
    {
        CapabilityCardinality.Many => ManyValue,
        CapabilityCardinality.OnePerBoundary => OnePerBoundaryValue,
        CapabilityCardinality.OnePerLayer => OnePerLayerValue,
        CapabilityCardinality.OnePerModule => OnePerModuleValue,
        _ => throw new ArgumentOutOfRangeException(nameof(cardinality), cardinality, "Unknown capability cardinality.")
    };
}

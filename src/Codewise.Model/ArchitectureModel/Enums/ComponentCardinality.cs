namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// How many components of a component type may exist in a module.
/// </summary>
public enum ComponentCardinality
{
    /// <summary>No structural limit.</summary>
    Many,

    /// <summary>At most one component per module-local boundary binding.</summary>
    OnePerBoundary,

    /// <summary>At most one component in the layer of the module.</summary>
    OnePerLayer,

    /// <summary>At most one component in the module.</summary>
    OnePerModule
}

public static class ComponentCardinalities
{
    public const string ManyValue = "many";
    public const string OnePerBoundaryValue = "one-per-boundary";
    public const string OnePerLayerValue = "one-per-layer";
    public const string OnePerModuleValue = "one-per-module";

    public static ComponentCardinality Parse(string? value, string? parameterName = null) =>
        value?.Trim().ToLowerInvariant() switch
        {
            ManyValue => ComponentCardinality.Many,
            OnePerBoundaryValue => ComponentCardinality.OnePerBoundary,
            OnePerLayerValue => ComponentCardinality.OnePerLayer,
            OnePerModuleValue => ComponentCardinality.OnePerModule,
            _ => throw new ArgumentException(
                $"Component cardinality '{value}' must be one of: {ManyValue}, "
                + $"{OnePerBoundaryValue}, {OnePerLayerValue}, {OnePerModuleValue}.",
                parameterName)
        };

    public static ComponentCardinality ParseOrMany(string? value, string? parameterName = null) =>
        string.IsNullOrWhiteSpace(value) ? ComponentCardinality.Many : Parse(value, parameterName);

    public static string ToWire(this ComponentCardinality cardinality) => cardinality switch
    {
        ComponentCardinality.Many => ManyValue,
        ComponentCardinality.OnePerBoundary => OnePerBoundaryValue,
        ComponentCardinality.OnePerLayer => OnePerLayerValue,
        ComponentCardinality.OnePerModule => OnePerModuleValue,
        _ => throw new ArgumentOutOfRangeException(nameof(cardinality), cardinality, "Unknown component cardinality.")
    };
}

using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// The architectural role of a layer inside a module. Regular layers are ordinary
/// horizontal slices; a module may also declare at most one Bottom and one Top layer.
/// </summary>
public enum LayerKind
{
    Regular,
    Bottom,
    Top
}

public static class LayerKinds
{
    public const string RegularValue = "regular";
    public const string BottomValue = "bottom";
    public const string TopValue = "top";

    public static LayerKind Parse(string? value, string? parameterName = null) =>
        value?.Trim().ToLowerInvariant() switch
        {
            RegularValue => LayerKind.Regular,
            BottomValue => LayerKind.Bottom,
            TopValue => LayerKind.Top,
            _ => throw new ArgumentException(
                $"Layer kind '{value}' must be one of: {RegularValue}, {BottomValue}, {TopValue}.",
                parameterName)
        };

    public static LayerKind ParseOrRegular(string? value, string? parameterName = null) =>
        string.IsNullOrWhiteSpace(value) ? LayerKind.Regular : Parse(value, parameterName);

    public static string ToWire(this LayerKind kind) => kind switch
    {
        LayerKind.Regular => RegularValue,
        LayerKind.Bottom => BottomValue,
        LayerKind.Top => TopValue,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown layer kind.")
    };

    public static string ToDisplay(this LayerKind kind) => kind switch
    {
        LayerKind.Regular => "Regular",
        LayerKind.Bottom => "Bottom",
        LayerKind.Top => "Top",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown layer kind.")
    };
}

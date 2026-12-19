using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>The value shape a component placeholder can be bound to.</summary>
public enum PlaceholderValueKind
{
    Text,
    Number,
    Boolean,
    File,
    Record
}

/// <summary>Parsing and wire formatting for <see cref="PlaceholderValueKind"/>.</summary>
public static class PlaceholderValueKinds
{
    public static bool TryParse(string? value, out PlaceholderValueKind kind)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "text":
                kind = PlaceholderValueKind.Text;
                return true;
            case "number":
                kind = PlaceholderValueKind.Number;
                return true;
            case "boolean":
                kind = PlaceholderValueKind.Boolean;
                return true;
            case "file":
                kind = PlaceholderValueKind.File;
                return true;
            case "record":
                kind = PlaceholderValueKind.Record;
                return true;
            default:
                kind = PlaceholderValueKind.Text;
                return false;
        }
    }

    public static PlaceholderValueKind Parse(string? value, string subject) =>
        TryParse(value, out var kind)
            ? kind
            : throw new ArgumentException(
                $"{subject} has an unsupported value type '{value}'. "
                + "Use text, number, boolean, file, or record.",
                nameof(value));

    public static string ToWireValue(this PlaceholderValueKind kind) => kind switch
    {
        PlaceholderValueKind.Text => "text",
        PlaceholderValueKind.Number => "number",
        PlaceholderValueKind.Boolean => "boolean",
        PlaceholderValueKind.File => "file",
        PlaceholderValueKind.Record => "record",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}

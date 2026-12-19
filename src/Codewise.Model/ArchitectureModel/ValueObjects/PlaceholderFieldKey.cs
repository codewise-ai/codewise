using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a placeholder field inside a placeholder.</summary>
public sealed record PlaceholderFieldKey
{
    private PlaceholderFieldKey(PlaceholderKey placeholder, string fieldPath)
    {
        Placeholder = placeholder;
        FieldPath = Normalize(fieldPath);
    }

    public PlaceholderKey Placeholder { get; }
    public string FieldPath { get; }

    public static PlaceholderFieldKey Create(PlaceholderKey placeholder, string fieldPath) =>
        new(placeholder, fieldPath);

    public string ToStorageKey()
    {
        var path = FieldPath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => IdentifierSegment.Create(segment, nameof(FieldPath)).Value);
        return $"{Placeholder.ToStorageKey()}/@FIELDS/{string.Join("/@FIELDS/", path)}";
    }

    private static string Normalize(string fieldPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldPath);
        var segments = fieldPath
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0)
        {
            throw new ArgumentException("A field path must contain at least one segment.", nameof(fieldPath));
        }

        foreach (var segment in segments)
        {
            _ = IdentifierSegment.Create(segment, nameof(fieldPath));
        }

        return string.Join('/', segments);
    }
}

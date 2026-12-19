using System.Text.Json;
using System.Text.Json.Serialization;

namespace Codewise.Cli.Updates;

/// <summary>One downloadable release archive for a runtime identifier (for example win-x64).</summary>
public sealed record UpdateAsset(
    [property: JsonPropertyName("file")] string File,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("sha256")] string Sha256);

/// <summary>The latest.json document published with every release and channel pointer.</summary>
public sealed record UpdateManifest(
    [property: JsonPropertyName("channel")] string Channel,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("publishedAt")] string? PublishedAt,
    [property: JsonPropertyName("assets")] IReadOnlyDictionary<string, UpdateAsset> Assets)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static UpdateManifest Parse(string json)
    {
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json, SerializerOptions)
            ?? throw new InvalidOperationException("The update manifest is empty.");
        if (string.IsNullOrWhiteSpace(manifest.Channel)
            || !SemanticVersion.TryParse(manifest.Version, out _)
            || manifest.Assets is null)
        {
            throw new InvalidOperationException("The update manifest is malformed.");
        }

        return manifest;
    }

    public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);
}

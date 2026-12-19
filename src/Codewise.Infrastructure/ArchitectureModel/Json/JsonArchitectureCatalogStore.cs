using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The file engine for standalone architectures. Each definition is one JSON file under the
/// <c>architectures</c> directory, named <c>{architectureId}.json</c>. Files written by older
/// versions with the <c>.architecture</c> extension are still read, and the next save replaces
/// them with the JSON file.
/// </summary>
public static class JsonArchitectureCatalogStore
{
    public const string DirectoryName = "architectures";
    public const string FileExtension = ".json";
    public const string LegacyFileExtension = ".architecture";

    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string ModelDirectory(string dataDirectory) =>
        Path.Combine(Path.GetFullPath(dataDirectory), DirectoryName);

    public static string PathFor(string directory, string architectureId) =>
        Path.Combine(directory, architectureId + FileExtension);

    private static string LegacyPathFor(string directory, string architectureId) =>
        Path.Combine(directory, architectureId + LegacyFileExtension);

    public static void EnsureExists(string directory) =>
        Directory.CreateDirectory(directory);

    public static IReadOnlyList<Architecture> Load(string directory) =>
        LoadDocuments(directory).Values.Select(document => document.ToDomain()).ToArray();

    public static Architecture? Find(string directory, string architectureId)
    {
        var path = ExistingPath(directory, architectureId);
        return path is null ? null : LoadDocument(path).ToDomain();
    }

    public static bool Exists(string directory, string architectureId) =>
        ExistingPath(directory, architectureId) is not null;

    private static string? ExistingPath(string directory, string architectureId)
    {
        var path = PathFor(directory, architectureId);
        if (File.Exists(path))
        {
            return path;
        }

        var legacyPath = LegacyPathFor(directory, architectureId);
        return File.Exists(legacyPath) ? legacyPath : null;
    }

    /// <summary>Every architecture document, keyed by id. Each value is a fresh document.</summary>
    public static IReadOnlyDictionary<string, ArchitectureDocument> LoadDocuments(string directory)
    {
        var documents = new Dictionary<string, ArchitectureDocument>(StringComparer.Ordinal);
        if (!Directory.Exists(directory))
        {
            return documents;
        }

        // The JSON file wins when both extensions exist, so a half-finished migration is safe.
        foreach (var pattern in new[] { "*" + FileExtension, "*" + LegacyFileExtension })
        {
            foreach (var path in Directory.EnumerateFiles(directory, pattern))
            {
                var document = LoadDocument(path);
                documents.TryAdd(document.Id, document);
            }
        }

        return documents;
    }

    internal static ArchitectureDocument LoadDocument(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<ArchitectureDocument>(stream, SerializerOptions)
                ?? throw new InvalidOperationException($"The architecture '{path}' is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The architecture '{path}' is not valid JSON: {exception.Message}", exception);
        }
    }

    public static void Save(string directory, Architecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        EnsureExists(directory);
        Write(PathFor(directory, architecture.Id), ArchitectureDocument.FromDomain(architecture));
        // Drop the pre-JSON file so one architecture never has two sources of truth.
        var legacyPath = LegacyPathFor(directory, architecture.Id);
        if (File.Exists(legacyPath))
        {
            File.Delete(legacyPath);
        }
    }

    public static void SaveAll(string directory, IReadOnlyList<Architecture> architectures)
    {
        ArgumentNullException.ThrowIfNull(architectures);
        EnsureExists(directory);
        foreach (var architecture in architectures)
        {
            Save(directory, architecture);
        }
    }

    internal static void Write(string path, ArchitectureDocument document)
    {
        var json = JsonSerializer.Serialize(document, SerializerOptions);

        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

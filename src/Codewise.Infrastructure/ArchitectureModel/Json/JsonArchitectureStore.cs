using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Codewise.Application.Workspace.Ports;
using Codewise.Infrastructure.BoundaryCatalog;
using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;

namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The JSON file engine and workspace lifecycle for the system-design document
/// (<c>system-design.json</c>): modules, their components and their capabilities. The
/// structure they point at lives in one <c>architectures/{id}.architecture</c> file each.
/// </summary>
public sealed class JsonArchitectureStore : IArchitectureModelStore
{
    public const string SystemFileName = "system-design.json";

    private const string LegacySystemFileName = "architecture.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public void CreateEmpty(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        Save(SystemPath(dataDirectory), []);
        JsonArchitectureCatalogStore.EnsureExists(
            JsonArchitectureCatalogStore.ModelDirectory(dataDirectory));
        JsonBoundaryCatalogStore.Save(
            JsonBoundaryCatalogStore.ModelPath(dataDirectory), new BoundaryCatalogModel());
    }

    public IModuleRepository Open(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        MigrateLegacyFiles(dataDirectory);
        return OpenRepository(dataDirectory);
    }

    public IModuleRepository OpenOrCreate(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        var systemPath = SystemPath(dataDirectory);
        if (!File.Exists(systemPath))
        {
            var legacyPath = Path.Combine(Path.GetFullPath(dataDirectory), LegacySystemFileName);
            if (File.Exists(legacyPath))
            {
                // The previous name held the modules and, before the split, their structure.
                // Copy it in; the load path migrates the content.
                File.Copy(legacyPath, systemPath);
            }
            else
            {
                Save(systemPath, []);
            }
        }

        MigrateLegacyFiles(dataDirectory);
        JsonArchitectureCatalogStore.EnsureExists(
            JsonArchitectureCatalogStore.ModelDirectory(dataDirectory));
        JsonBoundaryCatalogStore.EnsureExists(JsonBoundaryCatalogStore.ModelPath(dataDirectory));
        return OpenRepository(dataDirectory);
    }

    private static void MigrateLegacyFiles(string dataDirectory)
    {
        var systemPath = SystemPath(dataDirectory);
        if (!File.Exists(systemPath))
        {
            var legacyPath = Path.Combine(Path.GetFullPath(dataDirectory), LegacySystemFileName);
            if (File.Exists(legacyPath))
            {
                File.Copy(legacyPath, systemPath);
            }
        }

        MigrateLegacyCatalogFile(dataDirectory);
    }

    /// <summary>
    /// Splits the earlier single <c>architectures.json</c> into one
    /// <c>architectures/{id}.architecture</c> file per definition.
    /// </summary>
    private static void MigrateLegacyCatalogFile(string dataDirectory)
    {
        var legacyPath = Path.Combine(Path.GetFullPath(dataDirectory), "architectures.json");
        if (!File.Exists(legacyPath))
        {
            return;
        }

        {
            using var stream = File.OpenRead(legacyPath);
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.TryGetProperty("architectures", out var architectures)
                && architectures.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in architectures.EnumerateArray())
                {
                    var architecture = JsonSerializer.Deserialize<ArchitectureDocument>(
                        element.GetRawText(), SerializerOptions);
                    if (architecture is null)
                    {
                        continue;
                    }

                    JsonArchitectureCatalogStore.Write(
                        JsonArchitectureCatalogStore.PathFor(
                            JsonArchitectureCatalogStore.ModelDirectory(dataDirectory), architecture.Id),
                        architecture);
                }
            }
        }

        File.Move(legacyPath, legacyPath + ".migrated", overwrite: true);
    }

    public static string SystemPath(string dataDirectory) =>
        Path.Combine(Path.GetFullPath(dataDirectory), SystemFileName);

    internal static SystemDocument LoadDocument(string systemPath)
    {
        if (!File.Exists(systemPath))
        {
            throw new FileNotFoundException(
                $"The system design '{systemPath}' does not exist.", systemPath);
        }

        try
        {
            using var stream = File.OpenRead(systemPath);
            return JsonSerializer.Deserialize<SystemDocument>(stream, SerializerOptions)
                ?? throw new InvalidOperationException($"The system design '{systemPath}' is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The system design '{systemPath}' is not valid JSON: {exception.Message}", exception);
        }
    }

    internal static void Save(string systemPath, IReadOnlyList<Module> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        SaveDocument(systemPath, SystemDocument.FromDomain(modules));
    }

    internal static void SaveDocument(string systemPath, SystemDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var json = JsonSerializer.Serialize(document, SerializerOptions);

        var directory = Path.GetDirectoryName(systemPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, systemPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static IModuleRepository OpenRepository(string dataDirectory) =>
        new JsonArchitectureRepository(
            SystemPath(dataDirectory),
            JsonArchitectureCatalogStore.ModelDirectory(dataDirectory),
            new JsonBoundaryCatalogRepository(JsonBoundaryCatalogStore.ModelPath(dataDirectory)));
}

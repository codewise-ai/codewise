using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;

namespace Codewise.Infrastructure.BoundaryCatalog;

/// <summary>
/// The JSON persistence adapter for the product-level boundary catalog. Writes are atomic
/// (temporary file followed by a replace) so a failed save never truncates the catalog.
/// </summary>
public sealed class JsonBoundaryCatalogStore : IBoundaryCatalogModelStore
{
    private const string ModelFileName = "boundaries.json";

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
        Save(ModelPath(dataDirectory), new BoundaryCatalogModel());
    }

    public IBoundaryCatalogRepository Open(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        return new JsonBoundaryCatalogRepository(ModelPath(dataDirectory));
    }

    public IBoundaryCatalogRepository OpenOrCreate(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        var modelPath = ModelPath(dataDirectory);
        EnsureExists(modelPath);
        return new JsonBoundaryCatalogRepository(modelPath);
    }

    internal static void EnsureExists(string modelPath)
    {
        if (!File.Exists(modelPath))
        {
            Save(modelPath, new BoundaryCatalogModel());
        }
    }

    internal static string ModelPath(string dataDirectory) =>
        Path.Combine(Path.GetFullPath(dataDirectory), ModelFileName);

    internal static BoundaryCatalogModel Load(string modelPath)
    {
        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException(
                $"The boundary catalog '{modelPath}' does not exist.", modelPath);
        }

        try
        {
            using var stream = File.OpenRead(modelPath);
            var document = JsonSerializer.Deserialize<BoundaryCatalogDocument>(stream, SerializerOptions)
                ?? throw new InvalidOperationException(
                    $"The boundary catalog '{modelPath}' is empty.");
            return document.ToDomain();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The boundary catalog '{modelPath}' is not valid JSON: {exception.Message}", exception);
        }
    }

    internal static void Save(string modelPath, BoundaryCatalogModel catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var document = BoundaryCatalogDocument.FromDomain(catalog);
        var json = JsonSerializer.Serialize(document, SerializerOptions);

        var directory = Path.GetDirectoryName(modelPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, modelPath, overwrite: true);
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

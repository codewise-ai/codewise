using Codewise.Application.Shared.Ports;

namespace Codewise.Infrastructure.Shared;

/// <summary>
/// Stores model item specification sidecars under the storage root, addressed by model key.
/// This adapter owns the key-to-path convention, so callers never see or build storage paths.
/// </summary>
public sealed class ModelItemSpecificationStore : IModelItemSpecificationStore
{
    private readonly AssetFileStore _files;

    public ModelItemSpecificationStore(string projectDirectory)
        : this(projectDirectory, Path.Combine(projectDirectory, "specifications"))
    {
    }

    public ModelItemSpecificationStore(string projectDirectory, string specificationsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(specificationsDirectory);
        _files = new AssetFileStore(specificationsDirectory);
    }

    public bool Exists(string key) => _files.Exists(ToSpecificationPath(key));

    public SpecificationAsset Read(string key) => _files.Read(ToSpecificationPath(key), key);

    public SpecificationAsset Create(string key, string content) =>
        _files.Create(ToSpecificationPath(key), content, key);

    public SpecificationAsset Update(string key, SpecificationUpdate update) =>
        _files.Update(
            ToSpecificationPath(key),
            update.Content,
            update.ExpectedSha256
                ?? throw new ArgumentException("An update requires an expected hash.", nameof(update)),
            key);

    public void Delete(string key) => _files.Delete(ToSpecificationPath(key));

    /// <summary>
    /// Maps a model key to its sidecar specification path. This is the persisted
    /// convention for existing workspaces and must not change.
    /// </summary>
    private static string ToSpecificationPath(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var segments = key.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => segment.StartsWith('@')
                ? Uri.EscapeDataString(segment[1..].ToLowerInvariant())
                : Uri.EscapeDataString(segment))
            .ToArray();
        if (segments.Length == 0 || segments.Any(segment => segment is "." or ".."))
        {
            throw new ArgumentException(
                $"Model key '{key}' cannot be mapped to a specification asset.", nameof(key));
        }

        segments[^1] += ".md";
        return string.Join('/', segments);
    }
}

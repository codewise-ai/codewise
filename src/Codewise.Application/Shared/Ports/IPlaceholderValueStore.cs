namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Stores one placeholder value. The adapter owns the document format, the file sidecars,
/// the folder layout, and hashing. Callers hand in the model identity, the domain value graph
/// and a declaration; they never see JSON, file names, or storage paths.
/// </summary>
public interface IPlaceholderValueStore
{
    /// <summary>
    /// Reads the stored value, or null when none is stored. A null placeholder skips domain
    /// validation and accepts any stored shape.
    /// </summary>
    PlaceholderValueAsset? Read(
        PlaceholderValueKey key,
        ComponentPlaceholder? placeholder);

    /// <summary>
    /// Creates or replaces the stored value. A non-null expected hash enables optimistic
    /// concurrency against the current stored value.
    /// </summary>
    PlaceholderValueAsset Save(
        PlaceholderValueKey key,
        ComponentPlaceholder placeholder,
        object? value,
        string? expectedSha256 = null);

    void Delete(PlaceholderValueKey key);
}

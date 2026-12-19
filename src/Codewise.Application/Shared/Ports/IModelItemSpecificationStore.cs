
namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Stores model item specification sidecars by model identity. The adapter owns the physical
/// layout: callers never see or build storage paths.
/// </summary>
public interface IModelItemSpecificationStore
{
    bool Exists(string key);
    SpecificationAsset Read(string key);
    SpecificationAsset Create(string key, string content);
    SpecificationAsset Update(string key, SpecificationUpdate update);
    void Delete(string key);
}

public sealed class SpecificationAssetAlreadyExistsException(string asset)
    : IOException($"Specification asset already exists: {asset}");

public sealed class SpecificationAssetNotFoundException(string asset)
    : FileNotFoundException($"Specification asset was not found: {asset}", asset);

public sealed class SpecificationAssetConflictException(string asset)
    : IOException($"Specification asset changed since it was read; reload it before updating: {asset}");

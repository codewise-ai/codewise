namespace Codewise.Application.Shared.Ports;

/// <summary>Controls the lifecycle of the persisted boundary catalog inside a data directory.</summary>
public interface IBoundaryCatalogModelStore
{
    /// <summary>Writes an empty boundary catalog, creating the data directory when needed.</summary>
    void CreateEmpty(string dataDirectory);

    /// <summary>
    /// Returns a repository for the existing catalog; loading fails when it does not exist,
    /// so verification never creates anything.
    /// </summary>
    IBoundaryCatalogRepository Open(string dataDirectory);

    /// <summary>
    /// Returns a repository for the catalog, creating an empty catalog when it is missing.
    /// This is the long-running hosts' bootstrap path.
    /// </summary>
    IBoundaryCatalogRepository OpenOrCreate(string dataDirectory);
}

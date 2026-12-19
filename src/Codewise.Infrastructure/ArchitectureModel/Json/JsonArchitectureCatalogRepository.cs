namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>JSON persistence for the standalone architectures: one file per definition.</summary>
public sealed class JsonArchitectureCatalogRepository : IArchitectureRepository
{
    private readonly string _directory;
    private readonly object _sync = new();

    public JsonArchitectureCatalogRepository(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = Path.GetFullPath(directory);
    }

    public IReadOnlyList<Architecture> Load()
    {
        lock (_sync)
        {
            return JsonArchitectureCatalogStore.Load(_directory);
        }
    }

    public Architecture LoadArchitecture(string architectureId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(architectureId);
        lock (_sync)
        {
            return JsonArchitectureCatalogStore.Find(_directory, architectureId)
                ?? throw new KeyNotFoundException($"Architecture '{architectureId}' was not found.");
        }
    }

    public bool Exists(string architectureId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(architectureId);
        lock (_sync)
        {
            return JsonArchitectureCatalogStore.Exists(_directory, architectureId);
        }
    }

    public void Save(Architecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        lock (_sync)
        {
            JsonArchitectureCatalogStore.Save(_directory, architecture);
        }
    }

    public void SaveAll(IReadOnlyList<Architecture> architectures)
    {
        ArgumentNullException.ThrowIfNull(architectures);
        lock (_sync)
        {
            JsonArchitectureCatalogStore.SaveAll(_directory, architectures);
        }
    }
}

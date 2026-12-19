using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;

namespace Codewise.Infrastructure.BoundaryCatalog;

/// <summary>
/// The JSON persistence adapter for the product-level boundary catalog. It is also the read
/// snapshot source: every load produces a fresh instance.
/// </summary>
public sealed class JsonBoundaryCatalogRepository : IBoundaryCatalogRepository
{
    private readonly string _modelPath;
    private readonly object _sync = new();

    public JsonBoundaryCatalogRepository(string modelPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelPath);
        _modelPath = Path.GetFullPath(modelPath);
    }

    public string ModelPath => _modelPath;

    public BoundaryCatalogModel Load()
    {
        lock (_sync)
        {
            var catalog = JsonBoundaryCatalogStore.Load(_modelPath);
            catalog.Validate();
            return catalog;
        }
    }

    public BoundaryCatalogModel Read()
    {
        lock (_sync)
        {
            return JsonBoundaryCatalogStore.Load(_modelPath);
        }
    }

    public void Save(BoundaryCatalogModel catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        lock (_sync)
        {
            catalog.Validate();
            JsonBoundaryCatalogStore.Save(_modelPath, catalog);
        }
    }
}

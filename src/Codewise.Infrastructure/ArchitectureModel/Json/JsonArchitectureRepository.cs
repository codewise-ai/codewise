namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The JSON persistence adapter for modules. A module owns components and capabilities and
/// points at a standalone architecture stored under the <c>architectures</c> directory. Every
/// load materializes that architecture fresh, so each module sees only its own components.
/// </summary>
public sealed class JsonArchitectureRepository : IModuleRepository, IArchitectureRepository
{
    private readonly string _systemPath;
    private readonly string _catalogDirectory;
    private readonly IBoundaryCatalogRepository _boundaries;
    private readonly JsonArchitectureCatalogRepository _architectures;
    private readonly object _sync = new();

    public JsonArchitectureRepository(
        string systemPath,
        string catalogDirectory,
        IBoundaryCatalogRepository boundaries)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(systemPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogDirectory);
        ArgumentNullException.ThrowIfNull(boundaries);
        _systemPath = Path.GetFullPath(systemPath);
        _catalogDirectory = Path.GetFullPath(catalogDirectory);
        _boundaries = boundaries;
        _architectures = new JsonArchitectureCatalogRepository(_catalogDirectory);
    }

    /// <summary>Uses the <c>architectures</c> directory next to the given system file.</summary>
    public JsonArchitectureRepository(string systemPath, IBoundaryCatalogRepository boundaries)
        : this(
            systemPath,
            Path.Combine(
                Path.GetDirectoryName(Path.GetFullPath(systemPath))!,
                JsonArchitectureCatalogStore.DirectoryName),
            boundaries)
    {
    }

    public IReadOnlyList<Module> Load()
    {
        lock (_sync)
        {
            var modules = ReadCore();
            ArchitectureConsistency.Validate(modules, _boundaries.Load());
            return modules;
        }
    }

    public IReadOnlyList<Module> Read()
    {
        lock (_sync)
        {
            return ReadCore();
        }
    }

    // Architecture reads go through the modules so the result carries the components and
    // capabilities that belong to the modules using it.
    IReadOnlyList<Architecture> IArchitectureRepository.Load() =>
        _architectures.Load();

    Architecture IArchitectureRepository.LoadArchitecture(string architectureId)
    {
        lock (_sync)
        {
            return ReadCore()
                .FirstOrDefault(module => module.ArchitectureId == architectureId)
                ?.Architecture
                ?? throw new KeyNotFoundException(
                    $"Architecture '{architectureId}' was not found.");
        }
    }

    bool IArchitectureRepository.Exists(string architectureId) =>
        _architectures.Exists(architectureId);

    void IArchitectureRepository.Save(Architecture architecture) =>
        _architectures.Save(architecture);

    void IArchitectureRepository.SaveAll(IReadOnlyList<Architecture> architectures) =>
        _architectures.SaveAll(architectures);

    public Module LoadModule(string moduleId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleId);
        lock (_sync)
        {
            var modules = ReadCore();
            ArchitectureConsistency.Validate(modules, _boundaries.Load());
            return modules.SingleOrDefault(item => item.Id == moduleId)
                // Architecture-scoped pages address a module through its architecture.
                ?? modules.FirstOrDefault(item => item.ArchitectureId == moduleId)
                ?? throw new KeyNotFoundException($"Module '{moduleId}' was not found.");
        }
    }

    public void Save(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        lock (_sync)
        {
            var modules = ReadCore().ToList();
            var index = modules.FindIndex(item => item.Id == module.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Module '{module.Id}' was not found.");
            }

            modules[index] = module;
            ArchitectureConsistency.Validate(modules, _boundaries.Load());
            Write(modules);
        }
    }

    public void SaveAll(IReadOnlyList<Module> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        lock (_sync)
        {
            ArchitectureConsistency.Validate(modules, _boundaries.Load());
            Write(modules);
        }
    }

    /// <summary>
    /// Reads the system document, materializes each module's architecture, and upgrades a
    /// schema v2 model (structure stored per module) into standalone architecture files.
    /// </summary>
    private IReadOnlyList<Module> ReadCore()
    {
        var system = JsonArchitectureStore.LoadDocument(_systemPath);
        system.EnsureSupportedSchema();
        var documents = JsonArchitectureCatalogStore.LoadDocuments(_catalogDirectory)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        var migrated = system.SchemaVersion != SystemDocument.CurrentSchemaVersion;
        var carried = new Dictionary<string, Architecture>(StringComparer.Ordinal);
        foreach (var legacy in system.Modules.Where(module => module.IsLegacy))
        {
            if (documents.ContainsKey(legacy.EffectiveArchitectureId))
            {
                continue;
            }

            // Keep the instance, not just the document: it still carries the components and
            // capabilities that schema v2 stored inside the structure.
            var architecture = legacy.ExtractLegacyArchitecture();
            carried[legacy.EffectiveArchitectureId] = architecture;
            documents[legacy.EffectiveArchitectureId] = ArchitectureDocument.FromDomain(architecture);
            migrated = true;
        }

        if (migrated)
        {
            foreach (var document in documents.Values)
            {
                JsonArchitectureCatalogStore.Write(
                    JsonArchitectureCatalogStore.PathFor(_catalogDirectory, document.Id), document);
            }
        }

        // A fresh architecture per module: two modules can share a definition without
        // sharing the component instances projected through their component types.
        var modules = system.Modules
            .Select(module => carried.TryGetValue(module.EffectiveArchitectureId, out var carriedArchitecture)
                ? module.ToDomain(carriedArchitecture)
                : module.ToDomain(Materialize(documents)))
            .ToArray();

        if (migrated)
        {
            JsonArchitectureStore.Save(_systemPath, modules);
        }

        return modules;
    }

    private static IReadOnlyDictionary<string, Architecture> Materialize(
        IReadOnlyDictionary<string, ArchitectureDocument> documents) =>
        documents.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToDomain(),
            StringComparer.Ordinal);

    private void Write(IReadOnlyList<Module> modules)
    {
        JsonArchitectureStore.Save(_systemPath, modules);
        foreach (var module in modules)
        {
            JsonArchitectureCatalogStore.Save(_catalogDirectory, module.Architecture);
        }
    }
}

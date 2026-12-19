using Codewise.Infrastructure.BoundaryCatalog;
using Codewise.Model.BoundaryCatalog;

namespace Codewise.Application.Tests;

/// <summary>
/// Builds the same sample architecture the workspace used to load from its technical model.
/// Tests use the domain directly; JSON is only involved when persistence is under test.
/// </summary>
internal static class TestArchitecture
{
    public const string ModelFileName = "system-design.json";
    public const string BoundaryFileName = "boundaries.json";

    public static string ModelPath(string root) => Path.Combine(root, ModelFileName);

    public static string BoundaryPath(string root) => Path.Combine(root, BoundaryFileName);

    public static JsonArchitectureRepository CreateRepository(string root)
    {
        var boundaries = CreateBoundaryRepository(root);
        var repository = new JsonArchitectureRepository(ModelPath(root), boundaries);
        repository.SaveAll(CreateSample());
        return repository;
    }

    public static JsonArchitectureRepository OpenRepository(string root) =>
        new(ModelPath(root), OpenBoundaryRepository(root));

    public static JsonBoundaryCatalogRepository CreateBoundaryRepository(string root)
    {
        var repository = (JsonBoundaryCatalogRepository)new JsonBoundaryCatalogStore().OpenOrCreate(root);
        repository.Save(CreateSampleCatalog());
        return repository;
    }

    public static JsonBoundaryCatalogRepository OpenBoundaryRepository(string root) =>
        new(BoundaryPath(root));

    public static IReadOnlyList<Module> CreateSample()
    {
        var module = new Module("module", "module");
        module.AddBoundaryBinding("boundary", "boundary", "boundary");
        module.AddBoundaryBinding("internal", "internal", "internal");
        module.AddBoundaryBinding("external", "external", "external");
        var layer = new Layer("layer", "layer");
        var sharedLayer = new Layer("shared", "shared");
        var applicationLayer = new Layer("application", "application");
        applicationLayer.AddDependency("layer");
        applicationLayer.AddDependency("shared");
        module.AddLayer(layer);
        module.AddLayer(sharedLayer);
        module.AddLayer(applicationLayer);

        var persistence = new ComponentType(
            "persistence", "persistence", "abstract", "src/{{ componentId }}.cs",
            requiresTemplate: true);
        var repository = new ComponentType(
            "repository", "repository", "concrete", null,
            ComponentTypeKey.Create("module", "layer", "persistence"));
        repository.AddPlaceholder(new ComponentPlaceholder(
            "db-connection", "db-connection", PlaceholderValueKind.Text, false, []));
        repository.AddComponent(new Component(
            "user-repository", "user-repository", "boundary",
            new SourceFile("src/UserRepository.cs", null)));
        layer.AddComponentType(persistence);
        layer.AddComponentType(repository);

        var repositoryAccess = new CapabilityType("repository-access", "repository-access");
        repositoryAccess.AddSlot(new CapabilitySlot(
            "repository", true, ComponentTypeKey.Create("module", "layer", "repository").ToString()));
        repositoryAccess.AddCapability(new Capability(
            "user-repository-access", "user-repository-access",
            [
                new CapabilityComponent(
                    "repository", "user-repository", "layer", "boundary")
            ]));
        var otherAccess = new CapabilityType("other-access", "other-access");
        otherAccess.AddSlot(new CapabilitySlot(
            "repository", false, ComponentTypeKey.Create("module", "layer", "repository").ToString()));
        module.AddCapabilityType(repositoryAccess);
        module.AddCapabilityType(otherAccess);

        var billing = new Module("billing", "billing");
        billing.AddBoundaryBinding("billing-boundary", "billing-boundary", "billing-boundary");
        var billingLayer = new Layer("billing-layer", "billing-layer");
        var billingComponentType = new ComponentType(
            "billing-service", "billing-service", "concrete", "src/{{ componentId }}.cs");
        billingComponentType.AddComponent(new Component(
            "invoice-service", "invoice-service", "billing-boundary",
            new SourceFile("src/InvoiceService.cs", null)));
        billingLayer.AddComponentType(billingComponentType);
        billing.AddLayer(billingLayer);
        var invoiceAccess = new CapabilityType("invoice-access", "invoice-access");
        invoiceAccess.AddSlot(new CapabilitySlot(
            "billing-service", false,
            ComponentTypeKey.Create("billing", "billing-layer", "billing-service").ToString()));
        invoiceAccess.AddCapability(new Capability(
            "invoice-access", "invoice-access",
            [
                new CapabilityComponent(
                    "billing-service", "invoice-service", "billing-layer", "billing-boundary")
            ]));
        billing.AddCapabilityType(invoiceAccess);

        return [module, billing];
    }

    public static BoundaryCatalog CreateSampleCatalog()
    {
        var catalog = new BoundaryCatalog();
        catalog.Add(new Boundary("boundary", "boundary"));
        catalog.Add(new Boundary("internal", "internal"));
        catalog.Add(new Boundary("external", "external"));
        catalog.Add(new Boundary("billing-boundary", "billing-boundary"));
        return catalog;
    }

    public static IReadOnlyList<Module> LoadSample(JsonArchitectureRepository repository) => repository.Load();

    public static InMemoryArchitectureRepository CreateMemoryRepository() =>
        new(CreateSample(), CreateSampleCatalog());

    public static InMemoryBoundaryCatalogRepository CreateMemoryBoundaryRepository() =>
        new(CreateSampleCatalog());
}

internal static class ModuleListExtensions
{
    public static Module FindModule(this IReadOnlyList<Module> modules, string moduleId) =>
        modules.SingleOrDefault(item => item.Id == moduleId)
        ?? throw new KeyNotFoundException($"Module '{moduleId}' was not found.");
}

internal sealed class InMemoryArchitectureRepository(
    IReadOnlyList<Module> modules,
    BoundaryCatalog boundaries) : IModuleRepository, IArchitectureRepository
{
    public IReadOnlyList<Module> Current { get; private set; } = modules;

    public BoundaryCatalog Boundaries { get; } = boundaries;

    IReadOnlyList<Architecture> IArchitectureRepository.Load() =>
        Current.Select(module => module.Architecture).DistinctBy(item => item.Id).ToArray();

    Architecture IArchitectureRepository.LoadArchitecture(string architectureId) =>
        Current.Select(module => module.Architecture).FirstOrDefault(item => item.Id == architectureId)
        ?? throw new KeyNotFoundException($"Architecture '{architectureId}' was not found.");

    bool IArchitectureRepository.Exists(string architectureId) =>
        Current.Any(module => module.ArchitectureId == architectureId);

    void IArchitectureRepository.Save(Architecture architecture)
    {
    }

    void IArchitectureRepository.SaveAll(IReadOnlyList<Architecture> architectures)
    {
    }

    public IReadOnlyList<Module> Load()
    {
        ArchitectureConsistency.Validate(Current, Boundaries);
        return Current;
    }

    public IReadOnlyList<Module> Read() => Current;

    public Module LoadModule(string moduleId)
    {
        ArchitectureConsistency.Validate(Current, Boundaries);
        return Find(moduleId);
    }

    public void Save(Module module)
    {
        var list = Current.ToList();
        var index = list.FindIndex(item => item.Id == module.Id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"Module '{module.Id}' was not found.");
        }

        list[index] = module;
        ArchitectureConsistency.Validate(list, Boundaries);
        Current = list;
    }

    public void SaveAll(IReadOnlyList<Module> value)
    {
        ArchitectureConsistency.Validate(value, Boundaries);
        Current = value;
    }

    private Module Find(string moduleId) =>
        Current.SingleOrDefault(item => item.Id == moduleId)
        ?? throw new KeyNotFoundException($"Module '{moduleId}' was not found.");
}

internal sealed class InMemoryBoundaryCatalogRepository(BoundaryCatalog catalog)
    : IBoundaryCatalogRepository
{
    public BoundaryCatalog Current { get; private set; } = catalog;

    public BoundaryCatalog Load()
    {
        Current.Validate();
        return Current;
    }

    public BoundaryCatalog Read() => Current;

    public void Save(BoundaryCatalog value)
    {
        value.Validate();
        Current = value;
    }
}


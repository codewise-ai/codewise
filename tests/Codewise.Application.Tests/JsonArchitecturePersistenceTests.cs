
namespace Codewise.Application.Tests;

[TestClass]
public sealed class JsonArchitecturePersistenceTests
{
    [TestMethod]
    public void SaveAndLoad_RoundTripsTheAggregateAndItsIdentities()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var first = repository.Load();
        var firstUris = ReadIdentifiedKeys(
            repository, TestArchitecture.OpenBoundaryRepository(project.Root));

        repository.SaveAll(first);
        var second = repository.Load();
        var secondUris = ReadIdentifiedKeys(
            repository, TestArchitecture.OpenBoundaryRepository(project.Root));

        CollectionAssert.AreEqual(firstUris, secondUris);

        var componentType = second.FindModule("module").FindComponentType("layer", "repository");
        Assert.AreEqual("concrete", componentType.Kind);
        Assert.IsNull(componentType.FilePathTemplate);
        Assert.IsFalse(componentType.RequiresTemplate);
        Assert.IsTrue(second.FindModule("module").FindComponentType("layer", "persistence").RequiresTemplate);
        Assert.AreEqual("module/layer/persistence", componentType.BaseComponentType!.ToString());
        var placeholder = componentType.Placeholders.Single();
        Assert.AreEqual("db-connection", placeholder.Id);
        Assert.AreEqual("text", placeholder.Kind.ToWireValue());
        Assert.IsFalse(placeholder.Many);

        var component = componentType.Components.Single();
        Assert.AreEqual("user-repository", component.Id);
        Assert.AreEqual("boundary", component.BoundaryBindingId);
        Assert.AreEqual("src/UserRepository.cs", component.SourceFile!.RelativePath);

        Assert.AreEqual(2, second.Count);
        Assert.AreEqual(1, second[0].CapabilityTypes.Single(type => type.Id == "repository-access").Slots.Count);
    }

    [TestMethod]
    public void SaveAndLoad_RoundTripsBoundaryParent()
    {
        using var project = new TemporaryProject();
        TestArchitecture.CreateRepository(project.Root);
        var boundaries = TestArchitecture.OpenBoundaryRepository(project.Root);
        var catalog = boundaries.Load();
        catalog.Add(new Boundary("parent", "Parent"));
        catalog.Add(new Boundary("child", "Child", "parent"));
        boundaries.Save(catalog);

        var reloaded = TestArchitecture.OpenBoundaryRepository(project.Root).Load();

        Assert.AreEqual("parent", reloaded.Find("child").ParentBoundaryId);
    }

    [TestMethod]
    public void SaveAndLoad_KeepsACustomizedImplicitBindingId()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var model = repository.Load();
        var module = model.FindModule("module");
        module.UpdateBoundaryBinding(
            BoundaryIds.Shared, "core", "Core", BoundaryIds.Shared);
        repository.SaveAll(model);

        var reloaded = TestArchitecture.OpenRepository(project.Root).Load()
            .FindModule("module");
        var sharedBinding = reloaded.BoundaryBindings.Single(
            binding => binding.TargetBoundaryId == BoundaryIds.Shared);

        Assert.AreEqual("core", sharedBinding.Id);
        Assert.AreEqual("Core", sharedBinding.Name);
        Assert.AreEqual(
            BoundaryIds.Shared,
            reloaded.ResolveBoundaryId(sharedBinding.Id));
        reloaded.Validate();
    }

    [TestMethod]
    public void SaveAndLoad_RoundTripsComponentCardinality()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var architectures = (IArchitectureRepository)repository;
        var architecture = architectures.LoadArchitecture("module");
        architecture.AddComponentType(
            "layer", "routes", "Routes", "concrete", "src/{{ componentId }}.cs",
            null, null, cardinality: ComponentCardinality.OnePerModule);
        architectures.Save(architecture);

        var reloaded = ((IArchitectureRepository)TestArchitecture.OpenRepository(project.Root))
            .LoadArchitecture("module");
        var componentType = reloaded.FindComponentType("layer", "routes");
        Assert.AreEqual(ComponentCardinality.OnePerModule, componentType.DeclaredCardinality);
        Assert.AreEqual(
            ComponentCardinality.OnePerModule,
            componentType.EffectiveCardinality(reloaded.GetComponentTypeHierarchy("layer", "routes")));
    }

    [TestMethod]
    public void Read_RejectsUnknownPlaceholderValueMembers()
    {
        using var project = new TemporaryProject();
        var path = TestArchitecture.ModelPath(project.Root);
        File.WriteAllText(path, """
            {
              "schemaVersion": 1,
              "modules": [
                {
                  "id": "module", "name": "module",
                  "layers": [
                    {
                      "id": "layer", "name": "layer", "kind": "regular",
                      "componentTypes": [
                        {
                          "id": "repository", "name": "repository", "kind": "concrete",
                          "components": [
                            {
                              "id": "user-repository", "name": "user-repository", "boundaryId": "boundary",
                              "placeholderValues": [
                                { "id": "db-connection", "path": ".codewise/placeholder-values/db-connection.txt", "sha256": "ABC" }
                              ]
                            }
                          ]
                        }
                      ]
                    }
                  ]
                }
              ],
              "features": []
            }
            """);
        var repository = new JsonArchitectureRepository(
            path, TestArchitecture.OpenBoundaryRepository(project.Root));

        Assert.ThrowsExactly<InvalidOperationException>(() => repository.Read());
    }

    [TestMethod]
    public void Load_RejectsAnUnsupportedSchemaVersion()
    {
        using var project = new TemporaryProject();
        var path = TestArchitecture.ModelPath(project.Root);
        File.WriteAllText(path, """
            { "schemaVersion": 99, "modules": [], "features": [] }
            """);

        var repository = new JsonArchitectureRepository(
            path, TestArchitecture.OpenBoundaryRepository(project.Root));

        var exception = Assert.Throws<InvalidOperationException>(() => repository.Load());
        StringAssert.Contains(exception.Message, "schema version");
    }

    [TestMethod]
    public void OpenOrCreate_StartsEmptyWhenTheModelDoesNotExist()
    {
        using var project = new TemporaryProject();
        var path = TestArchitecture.ModelPath(project.Root);

        var repository = new JsonArchitectureStore().OpenOrCreate(project.Root);

        Assert.AreEqual(0, repository.Read().Count);
        Assert.IsTrue(File.Exists(path));
    }

    [TestMethod]
    public void Load_ReportsInvalidJsonWithTheModelPath()
    {
        using var project = new TemporaryProject();
        var path = TestArchitecture.ModelPath(project.Root);
        File.WriteAllText(path, "{ not json");

        var repository = new JsonArchitectureRepository(
            path, TestArchitecture.OpenBoundaryRepository(project.Root));

        var exception = Assert.Throws<InvalidOperationException>(() => repository.Read());
        StringAssert.Contains(exception.Message, path);
    }

    private static string[] ReadIdentifiedKeys(
        IModuleRepository repository,
        IBoundaryCatalogRepository boundaries)
    {
        var readModel = new GetArchitectureModel(repository, boundaries)
            .Execute(new ArchitectureReadModelRequest([null], [null], [null]));
        var pending = new Stack<ArchitectureModelItem>(
            readModel.Boundaries.Cast<ArchitectureModelItem>()
                .Concat(readModel.Modules));
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var keys = new List<string>();
        while (pending.TryPop(out var item))
        {
            if (!visited.Add(item.Key))
            {
                continue;
            }

            if (item.Id is not null)
            {
                keys.Add(item.Key);
            }

            foreach (var child in Children(item))
            {
                pending.Push(child);
            }
        }

        return keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
    }

    private static IEnumerable<ArchitectureModelItem> Children(ArchitectureModelItem item)
    {
        switch (item)
        {
            case ArchitectureModule module:
                foreach (var child in module.Layers.Cast<ArchitectureModelItem>()
                    .Concat(module.CapabilityTypes)) yield return child;
                break;
            case ArchitectureLayer layer:
                foreach (var child in layer.Dependencies.Cast<ArchitectureModelItem>()
                    .Concat(layer.ComponentTypes)) yield return child;
                break;
            case ArchitectureComponentType componentType:
                if (componentType.BaseComponentType is not null) yield return componentType.BaseComponentType;
                foreach (var child in componentType.Placeholders.Cast<ArchitectureModelItem>()
                    .Concat(componentType.Components)) yield return child;
                break;
            case ArchitecturePlaceholder placeholder:
                foreach (var child in placeholder.Fields) yield return child;
                break;
            case ArchitecturePlaceholderField field:
                foreach (var child in field.Fields) yield return child;
                break;
            case ArchitectureComponent component:
                if (component.SourceFile is not null) yield return component.SourceFile;
                if (component.Boundary is not null) yield return component.Boundary;
                foreach (var child in component.PlaceholderValues) yield return child;
                break;
            case ArchitectureBoundary boundary:
                foreach (var child in boundary.Dependencies) yield return child;
                break;
            case ArchitectureCapabilityType capabilityType:
                foreach (var child in capabilityType.Slots.Cast<ArchitectureModelItem>()
                    .Concat(capabilityType.Capabilities)) yield return child;
                break;
            case ArchitectureCapabilitySlot slot when slot.ComponentType is not null:
                yield return slot.ComponentType;
                break;
            case ArchitectureCapability capability:
                foreach (var component in capability.Components) yield return component;
                break;
            case ArchitectureCapabilityComponent component:
                if (component.Component is not null) yield return component.Component;
                if (component.Slot is not null) yield return component.Slot;
                if (component.Layer is not null) yield return component.Layer;
                if (component.BoundaryBinding is not null) yield return component.BoundaryBinding;
                if (component.Boundary is not null) yield return component.Boundary;
                break;
        }
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-json-{Guid.NewGuid():N}");

        public TemporaryProject() => Directory.CreateDirectory(Root);

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}


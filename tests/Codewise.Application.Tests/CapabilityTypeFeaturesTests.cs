namespace Codewise.Application.Tests;

[TestClass]
public sealed class CapabilityTypeFeaturesTests
{
    private const string RepositoryTypeKey = "module/layer/repository";

    [TestMethod]
    public void CreateCapabilityType_PersistsCardinality()
    {
        using var project = new TemporaryProject();
        var create = new CreateCapabilityType(TestArchitecture.CreateRepository(project.Root));

        var created = create.Execute(new CreateCapabilityTypeRequest(
            "module", "seed", "Seed", "one-per-module"));

        Assert.AreEqual("one-per-module", created.Cardinality);
        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("seed");
        Assert.AreEqual(CapabilityCardinality.OnePerModule, reloaded.Cardinality);
    }

    [TestMethod]
    public void UpdateCapabilityType_ChangesCardinalityAndRejectsUnknownValue()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var update = new UpdateCapabilityType(repository);

        var updated = update.Execute(new UpdateCapabilityTypeRequest(
            "module", "repository-access", "Repository access", "one-per-boundary"));

        Assert.AreEqual("one-per-boundary", updated.Cardinality);
        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("repository-access");
        Assert.AreEqual(CapabilityCardinality.OnePerBoundary, reloaded.Cardinality);
        Assert.ThrowsExactly<ArgumentException>(() => update.Execute(
            new UpdateCapabilityTypeRequest("module", "repository-access", "Repository access", "bogus")));
    }

    [TestMethod]
    public void CreateSlot_PersistsForcedPlaceholderValues()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var store = Store(project.Root);
        var create = new CreateCapabilitySlot(
            repository, TestPlaceholderValues.Format, new PlaceholderValueBinder(), store);

        var slot = create.Execute(new CreateCapabilitySlotRequest(
            "module",
            "repository-access",
            "audit",
            true,
            RepositoryTypeKey,
            new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));

        StringAssert.Contains(slot.PlaceholderValues["db-connection"], "Server=localhost");
        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("repository-access")
            .FindSlot("audit");
        var forced = reloaded.PlaceholderValues.Single();
        Assert.AreEqual("db-connection", forced.Id);
        Assert.IsFalse(string.IsNullOrWhiteSpace(forced.Sha256));

        var architectureJson = File.ReadAllText(
            Path.Combine(project.Root, "architectures", "module.json"));
        Assert.IsFalse(architectureJson.Contains("Server=localhost", StringComparison.Ordinal));
        var valuePath = Path.Combine(
            project.Root, "architectures", "module", "capability-types", "repository-access",
            "slots", "audit", "placeholdervalues", "db-connection.json");
        Assert.IsTrue(File.Exists(valuePath));
        Assert.IsNotNull(store.Read(
            PlaceholderValueKey.Create("module", "repository-access", "audit", "db-connection"),
            new ComponentPlaceholder("db-connection", "db-connection", PlaceholderValueKind.Text, false, [])));
    }

    [TestMethod]
    public void CreateSlot_RejectsUnknownAndInvalidForcedPlaceholderValues()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var create = new CreateCapabilitySlot(
            repository, TestPlaceholderValues.Format, new PlaceholderValueBinder(), Store(project.Root));

        var unknown = Assert.ThrowsExactly<InvalidOperationException>(() => create.Execute(
            new CreateCapabilitySlotRequest(
                "module", "repository-access", "audit", true, RepositoryTypeKey,
                new Dictionary<string, string> { ["missing"] = "x" })));
        StringAssert.Contains(unknown.Message, "not declared");

        Assert.ThrowsExactly<InvalidOperationException>(() => create.Execute(
            new CreateCapabilitySlotRequest(
                "module", "repository-access", "audit", true, RepositoryTypeKey,
                new Dictionary<string, string> { ["db-connection"] = "- one\n- two" })));
    }

    [TestMethod]
    public void SetCapability_RequiresComponentPlaceholderToMatchSlotForcedValue()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var format = TestPlaceholderValues.Format;
        var binder = new PlaceholderValueBinder();
        var store = Store(project.Root);
        var createType = new CreateCapabilityType(repository);
        var createSlot = new CreateCapabilitySlot(repository, format, binder, store);
        var setCapability = new SetCapability(repository);
        var setPlaceholder = new SetPlaceholderValue(repository, format, binder, store);

        createType.Execute(new CreateCapabilityTypeRequest("module", "seed", "Seed"));
        createSlot.Execute(new CreateCapabilitySlotRequest(
            "module", "seed", "repository", false, RepositoryTypeKey,
            new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));
        var componentKey = ComponentKey.Create("module", "layer", "repository", "user-repository");
        setPlaceholder.Execute(new SetPlaceholderValueRequest(
            PlaceholderValueKey.Create(componentKey, "db-connection"),
            new SpecificationUpdate("Server=localhost", null)));

        Assert.IsTrue(setCapability.Execute(new SetCapabilityRequest(
            "module", "seed", "seed-1", "Seed 1",
            [new CapabilityComponentInput("repository", "user-repository", "layer", "boundary")])).Created);

        var mismatch = Assert.ThrowsExactly<InvalidOperationException>(() =>
            setPlaceholder.Execute(new SetPlaceholderValueRequest(
                PlaceholderValueKey.Create(componentKey, "db-connection"),
                new SpecificationUpdate("Server=other", null))));
        StringAssert.Contains(mismatch.Message, "forces placeholder 'db-connection'");
    }

    [TestMethod]
    public void SetCapability_RejectsComponentWithDifferentForcedPlaceholderValue()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var format = TestPlaceholderValues.Format;
        var binder = new PlaceholderValueBinder();
        var store = Store(project.Root);
        new CreateCapabilityType(repository).Execute(new CreateCapabilityTypeRequest("module", "seed", "Seed"));
        new CreateCapabilitySlot(repository, format, binder, store).Execute(
            new CreateCapabilitySlotRequest(
                "module", "seed", "repository", false, RepositoryTypeKey,
                new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));
        var componentKey = ComponentKey.Create("module", "layer", "repository", "user-repository");
        new SetPlaceholderValue(repository, format, binder, store).Execute(
            new SetPlaceholderValueRequest(
                PlaceholderValueKey.Create(componentKey, "db-connection"),
                new SpecificationUpdate("Server=other", null)));

        var mismatch = Assert.ThrowsExactly<InvalidOperationException>(() =>
            new SetCapability(repository).Execute(new SetCapabilityRequest(
                "module", "seed", "seed-1", "Seed 1",
                [new CapabilityComponentInput("repository", "user-repository", "layer", "boundary")])));
        StringAssert.Contains(mismatch.Message, "forces placeholder 'db-connection'");
        StringAssert.Contains(mismatch.Message, "different value");
    }

    [TestMethod]
    public void UpdateAndDeleteSlot_CleanUpForcedPlaceholderValueFiles()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var format = TestPlaceholderValues.Format;
        var binder = new PlaceholderValueBinder();
        var store = Store(project.Root);
        var create = new CreateCapabilitySlot(repository, format, binder, store);
        var update = new UpdateCapabilitySlot(repository, format, binder, store);
        var delete = new DeleteCapabilitySlot(repository, store);
        var valueDirectory = Path.Combine(
            project.Root, "architectures", "module", "capability-types", "repository-access",
            "slots", "audit", "placeholdervalues");
        var valuePath = Path.Combine(valueDirectory, "db-connection.json");

        create.Execute(new CreateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey,
            new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));
        Assert.IsTrue(File.Exists(valuePath));

        update.Execute(new UpdateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey));
        Assert.IsFalse(File.Exists(valuePath));

        update.Execute(new UpdateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey,
            new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));
        Assert.IsTrue(File.Exists(valuePath));
        delete.Execute(new DeleteCapabilitySlotRequest("module", "repository-access", "audit"));
        Assert.IsFalse(File.Exists(valuePath));
    }

    [TestMethod]
    public void ReadModel_ReturnsFormattedForcedPlaceholderContent()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var format = TestPlaceholderValues.Format;
        var binder = new PlaceholderValueBinder();
        var store = Store(project.Root);
        new CreateCapabilitySlot(repository, format, binder, store).Execute(
            new CreateCapabilitySlotRequest(
                "module", "repository-access", "audit", true, RepositoryTypeKey,
                new Dictionary<string, string> { ["db-connection"] = "Server=localhost" }));

        var readModel = new GetArchitectureModel(
                TestArchitecture.OpenRepository(project.Root),
                TestArchitecture.OpenBoundaryRepository(project.Root),
                placeholderValues: store,
                placeholderFormat: format)
            .Execute(new ArchitectureReadModelRequest(["module"]));
        var slot = readModel.Modules[0].CapabilityTypes
            .Single(type => type.Id == "repository-access")
            .Slots.Single(item => item.Id == "audit");
        var forced = slot.PlaceholderValues.Single();

        Assert.AreEqual("db-connection", forced.Id);
        StringAssert.Contains(forced.Content, "Server=localhost");
    }

    [TestMethod]
    public void CapabilityCardinality_LimitsCapabilitiesPerModuleLayerAndBoundary()
    {
        var module = new Module("module", "Module");
        module.AddBoundaryBinding("boundary", "Boundary", "boundary");
        module.AddBoundaryBinding("other", "Other", "other");
        var layer = new Layer("layer", "Layer");
        var layer2 = new Layer("layer2", "Layer 2");
        module.AddLayer(layer);
        module.AddLayer(layer2);
        var repository = new ComponentType("repository", "Repository", "concrete", "src/{{ componentId }}.cs");
        var repository2 = new ComponentType("repository2", "Repository 2", "concrete", "src/r2/{{ componentId }}.cs");
        repository.AddComponent(new Component("c1", "C1", "boundary", new SourceFile("src/c1.cs", "h")));
        repository.AddComponent(new Component("c2", "C2", "other", new SourceFile("src/c2.cs", "h")));
        repository2.AddComponent(new Component("c3", "C3", "boundary", new SourceFile("src/r2/c3.cs", "h")));
        repository2.AddComponent(new Component("c4", "C4", "other", new SourceFile("src/r2/c4.cs", "h")));
        layer.AddComponentType(repository);
        layer2.AddComponentType(repository2);

        var perModule = new CapabilityType("per-module", "Per module", CapabilityCardinality.OnePerModule);
        perModule.AddSlot(new CapabilitySlot("repo", false, "module/layer/repository"));
        module.AddCapabilityType(perModule);
        Assert.IsTrue(module.WriteCapability(
            "per-module", "a", "A", [new CapabilityComponent("repo", "c1", "layer", "boundary")]));
        Assert.ThrowsExactly<InvalidOperationException>(() => module.WriteCapability(
            "per-module", "b", "B", [new CapabilityComponent("repo", "c2", "layer", "other")]));

        var perLayer = new CapabilityType("per-layer", "Per layer", CapabilityCardinality.OnePerLayer);
        perLayer.AddSlot(new CapabilitySlot("repo", true, "module/layer/repository"));
        perLayer.AddSlot(new CapabilitySlot("repo2", true, "module/layer2/repository2"));
        module.AddCapabilityType(perLayer);
        Assert.IsTrue(module.WriteCapability(
            "per-layer", "a", "A", [new CapabilityComponent("repo", "c1", "layer", "boundary")]));
        Assert.IsTrue(module.WriteCapability(
            "per-layer", "b", "B", [new CapabilityComponent("repo2", "c3", "layer2", "boundary")]));
        Assert.ThrowsExactly<InvalidOperationException>(() => module.WriteCapability(
            "per-layer", "c", "C", [new CapabilityComponent("repo", "c2", "layer", "other")]));

        var perBoundary = new CapabilityType("per-boundary", "Per boundary", CapabilityCardinality.OnePerBoundary);
        perBoundary.AddSlot(new CapabilitySlot("repo", true, "module/layer/repository"));
        perBoundary.AddSlot(new CapabilitySlot("repo2", true, "module/layer2/repository2"));
        module.AddCapabilityType(perBoundary);
        Assert.IsTrue(module.WriteCapability(
            "per-boundary", "a", "A", [new CapabilityComponent("repo", "c1", "layer", "boundary")]));
        Assert.IsTrue(module.WriteCapability(
            "per-boundary", "b", "B", [new CapabilityComponent("repo2", "c4", "layer2", "other")]));
        Assert.ThrowsExactly<InvalidOperationException>(() => module.WriteCapability(
            "per-boundary", "c", "C", [new CapabilityComponent("repo", "c2", "layer", "boundary")]));
    }

    private static PlaceholderValueStore Store(string root) =>
        new(Path.Combine(root, "specifications"), root);

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-capability-type-feature-tests-{Guid.NewGuid():N}");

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

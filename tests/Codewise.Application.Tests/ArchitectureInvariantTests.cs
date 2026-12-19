
namespace Codewise.Application.Tests;

[TestClass]
public sealed class ArchitectureInvariantTests
{
    [TestMethod]
    public void Hierarchy_UsesNearestAncestorForPlaceholdersAndPathTemplate()
    {
        var (_, module, layer) = CreateWorkspace();
        AddType(layer, "persistence", "abstract", "src/{{ componentId }}.cs", null,
            new ComponentPlaceholder("base-key", "Root base", PlaceholderValueKind.Text, false, []));
        AddType(layer, "store", "abstract", null, Uri("persistence"),
            new ComponentPlaceholder("base-key", "Middle base", PlaceholderValueKind.Text, false, []),
            new ComponentPlaceholder("store-key", "Store", PlaceholderValueKind.Text, false, []));
        var repository = AddType(layer, "repository", "concrete", null, Uri("store"),
            new ComponentPlaceholder("db-connection", "Database", PlaceholderValueKind.Text, false, []),
            new ComponentPlaceholder("base-key", "Leaf base", PlaceholderValueKind.Text, false, []));

        var hierarchy = module.GetComponentTypeHierarchy("layer", "repository");

        CollectionAssert.AreEqual(
            new[] { "repository", "store", "persistence" },
            hierarchy.Select(item => item.Id).ToArray());
        Assert.AreEqual("src/{{ componentId }}.cs", repository.EffectiveFilePathTemplate(hierarchy));
        var effective = repository.EffectivePlaceholders(hierarchy);
        CollectionAssert.AreEquivalent(
            new[] { "db-connection", "base-key", "store-key" },
            effective.Select(item => item.Id).ToArray());
        Assert.AreEqual("Leaf base", effective.Single(item => item.Id == "base-key").Name);
    }

    [TestMethod]
    public void UpdateComponentType_RejectsSelfDescendantsCyclesAndDuplicatePlaceholders()
    {
        var (_, module, layer) = CreateWorkspace();
        AddType(layer, "persistence", "abstract", "src/{{ componentId }}.cs", null);
        AddType(layer, "repository", "concrete", null, Uri("persistence"));

        Assert.Throws<InvalidOperationException>(() => module.UpdateComponentType(
            "layer", "repository", "Repository", "concrete", null, Uri("repository").ToString(), null));
        Assert.Throws<InvalidOperationException>(() => module.UpdateComponentType(
            "layer", "persistence", "Persistence", "abstract", null, Uri("repository").ToString(), null));
        Assert.Throws<ArgumentException>(() => module.UpdateComponentType(
            "layer", "repository", "Repository", "concrete", null, "repository", null));
        Assert.Throws<InvalidOperationException>(() => module.UpdateComponentType(
            "layer", "repository", "Repository", "concrete", null, null,
            [
                new ComponentPlaceholder("db-connection", "Connection", PlaceholderValueKind.Text, false, []),
                new ComponentPlaceholder("db-connection", "Duplicate", PlaceholderValueKind.Text, false, [])
            ]));

        var first = new ComponentType("first", "First", "abstract", baseComponentType: Uri("second"));
        var second = new ComponentType("second", "Second", "abstract", baseComponentType: Uri("first"));
        layer.AddComponentType(first);
        layer.AddComponentType(second);

        Assert.Throws<InvalidOperationException>(() =>
            module.GetComponentTypeHierarchy("layer", "first"));
    }

    [TestMethod]
    public void WriteCapability_RejectsUnknownSlotUnknownComponentAndTypeMismatch()
    {
        var (_, module, layer) = CreateWorkspace();
        var repository = AddType(layer, "repository", "concrete", "src/{{ componentId }}.cs", null);
        var persistence = AddType(layer, "persistence", "abstract", "src/{{ componentId }}.cs", null);
        repository.AddComponent(new Component(
            "repository-component", "Repository", "boundary", new SourceFile("src/Repository.cs", "hash")));
        persistence.AddComponent(new Component(
            "persistence-component", "Persistence", "boundary", new SourceFile("src/Persistence.cs", "hash")));
        var access = new CapabilityType("access", "Access");
        access.AddSlot(new CapabilitySlot("repository", false, "module/layer/repository"));
        module.AddCapabilityType(access);

        Assert.Throws<KeyNotFoundException>(() => module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("missing", "repository-component", "layer", "boundary")]));
        Assert.Throws<KeyNotFoundException>(() => module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "missing-component", "layer", "boundary")]));
        var mismatch = Assert.Throws<InvalidOperationException>(() => module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "persistence-component", "layer", "boundary")]));
        StringAssert.Contains(mismatch.Message, "requires a component of type 'repository'");
        var wrongLayer = Assert.Throws<InvalidOperationException>(() => module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "repository-component", "other", "boundary")]));
        StringAssert.Contains(wrongLayer.Message, "declares layer 'other'");
        var wrongBoundary = Assert.Throws<InvalidOperationException>(() => module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "repository-component", "layer", "other")]));
        StringAssert.Contains(wrongBoundary.Message, "declares boundary 'other'");

        Assert.IsTrue(module.WriteCapability(
            "access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "repository-component", "layer", "boundary")]));
        Assert.IsFalse(module.WriteCapability(
            "access", "candidate", "Renamed",
            [new CapabilityComponent("repository", "repository-component", "layer", "boundary")]));
    }

    [TestMethod]
    public void WriteCapability_StoresMultipleComponentContributionsAndRejectsDuplicateSlots()
    {
        var (_, module, layer) = CreateWorkspace();
        var repository = AddType(layer, "repository", "concrete", "src/{{ componentId }}.cs", null);
        var view = AddType(layer, "view", "concrete", "src/{{ componentId }}.cs", null);
        repository.AddComponent(new Component(
            "repository-component", "Repository", "boundary",
            new SourceFile("src/Repository.cs", "hash")));
        view.AddComponent(new Component(
            "view-component", "View", "boundary",
            new SourceFile("src/View.cs", "hash")));
        var cluster = new CapabilityType("cluster", "Cluster");
        cluster.AddSlot(new CapabilitySlot("repository", false, "module/layer/repository"));
        cluster.AddSlot(new CapabilitySlot("view", false, "module/layer/view"));
        module.AddCapabilityType(cluster);

        Assert.IsTrue(module.WriteCapability(
            "cluster", "order-cluster", "Order cluster",
            [
                new CapabilityComponent("repository", "repository-component", "layer", "boundary"),
                new CapabilityComponent("view", "view-component", "layer", "boundary")
            ]));

        var capability = module.FindCapabilityType("cluster").FindCapability("order-cluster")!;
        Assert.AreEqual(2, capability.Components.Count);
        Assert.AreEqual("view", capability.Components[1].SlotId);
        Assert.Throws<InvalidOperationException>(() => module.WriteCapability(
            "cluster", "order-cluster", "Order cluster",
            [
                new CapabilityComponent("repository", "repository-component", "layer", "boundary"),
                new CapabilityComponent("repository", "view-component", "layer", "boundary")
            ]));
    }

    [TestMethod]
    public void WriteComponent_RejectsDuplicateIdSourcePathAndUnknownBoundary()
    {
        var (_, module, layer) = CreateWorkspace();
        AddType(layer, "repository", "concrete", "src/{{ componentId }}.cs", null);
        AddType(layer, "other", "concrete", "src/{{ componentId }}.cs", null);

        Assert.IsTrue(module.WriteComponent(
            "layer", "repository", "shared", "Shared", "boundary",
            new SourceFile("src/shared.cs", "hash")));
        Assert.IsTrue(module.WriteComponent(
            "layer", "other", "shared", "Shared", "boundary",
            new SourceFile("src/other.cs", "hash")));
        Assert.Throws<InvalidOperationException>(() => module.WriteComponent(
            "layer", "other", "other-component", "Other", "boundary",
            new SourceFile("SRC\\SHARED.CS", "hash")));
        Assert.Throws<InvalidOperationException>(() => module.RegisterComponent(
            "layer", "repository", "shared", "Shared", "boundary",
            new SourceFile("src/otherShared.cs", "hash")));

        Assert.IsFalse(module.WriteComponent(
            "layer", "repository", "shared", "Renamed", "boundary",
            new SourceFile("src/shared.cs", "hash")));
    }

    [TestMethod]
    public void Validate_RejectsDuplicateSourcePathsDuplicateIdsAndMissingCapabilities()
    {
        var (duplicates, module, layer) = CreateWorkspace();
        var repository = AddType(layer, "repository", "concrete", "src/{{ componentId }}.cs", null);
        var other = AddType(layer, "other", "concrete", "src/{{ componentId }}.cs", null);
        var catalog = new BoundaryCatalog();
        catalog.Add(new Boundary("boundary", "Boundary"));
        repository.AddComponent(new Component(
            "one", "One", "boundary", new SourceFile("src/shared.cs", "hash")));
        other.AddComponent(new Component(
            "two", "Two", "boundary", new SourceFile("src/SHARED.cs", "hash")));
        Assert.Throws<InvalidOperationException>(() => ArchitectureConsistency.Validate(duplicates, catalog));

        var (duplicateIds, duplicateIdModule, duplicateIdLayer) = CreateWorkspace();
        var duplicateRepository = AddType(
            duplicateIdLayer, "repository", "concrete", "src/{{ componentId }}.cs", null);
        var duplicateOther = AddType(duplicateIdLayer, "other", "concrete", "src/{{ componentId }}.cs", null);
        duplicateRepository.AddComponent(new Component(
            "same", "First", "boundary", new SourceFile("src/first.cs", "hash")));
        duplicateOther.AddComponent(new Component(
            "same", "Second", "boundary", new SourceFile("src/second.cs", "hash")));
        ArchitectureConsistency.Validate(duplicateIds, catalog);

        duplicateRepository.AddComponent(new Component(
            "same", "Third", "boundary", new SourceFile("src/third.cs", "hash")));
        var duplicateIdError = Assert.Throws<InvalidOperationException>(
            () => ArchitectureConsistency.Validate(duplicateIds, catalog));
        StringAssert.Contains(duplicateIdError.Message, "Component ids are not unique");
    }

    [TestMethod]
    public void ComponentCardinality_LimitsComponentsPerBoundaryLayerAndModule()
    {
        var (_, module, layer) = CreateWorkspace();
        module.AddBoundaryBinding("other", "Other", "other");
        var routes = new ComponentType(
            "routes", "Routes", "concrete", "src/{{ componentId }}.cs",
            cardinality: ComponentCardinality.OnePerBoundary);
        layer.AddComponentType(routes);
        Assert.IsTrue(module.WriteComponent(
            "layer", "routes", "r1", "R1", "boundary", new SourceFile("src/r1.cs", "hash")));
        Assert.Throws<InvalidOperationException>(() => module.WriteComponent(
            "layer", "routes", "r2", "R2", "boundary", new SourceFile("src/r2.cs", "hash")));
        Assert.IsTrue(module.WriteComponent(
            "layer", "routes", "r2", "R2", "other", new SourceFile("src/r2.cs", "hash")));

        var single = new ComponentType(
            "single", "Single", "concrete", "src/single/{{ componentId }}.cs",
            cardinality: ComponentCardinality.OnePerModule);
        layer.AddComponentType(single);
        Assert.IsTrue(module.WriteComponent(
            "layer", "single", "s1", "S1", "boundary", new SourceFile("src/s1.cs", "hash")));
        Assert.Throws<InvalidOperationException>(() => module.WriteComponent(
            "layer", "single", "s2", "S2", "other", new SourceFile("src/s2.cs", "hash")));

        var baseType = new ComponentType(
            "cardinality-base", "Base", "abstract", "src/cardinality-base/{{ componentId }}.cs",
            cardinality: ComponentCardinality.OnePerLayer);
        layer.AddComponentType(baseType);
        var derived = new ComponentType(
            "cardinality-derived", "Derived", "concrete",
            "src/cardinality-derived/{{ componentId }}.cs",
            ComponentTypeKey.Create("module", "layer", "cardinality-base"));
        layer.AddComponentType(derived);
        Assert.AreEqual(
            ComponentCardinality.OnePerLayer,
            derived.EffectiveCardinality(
                module.GetComponentTypeHierarchy("layer", "cardinality-derived")));

        var layered = new ComponentType(
            "layered", "Layered", "concrete", "src/layered/{{ componentId }}.cs",
            cardinality: ComponentCardinality.OnePerLayer);
        layered.AddComponent(new Component("a", "A", "boundary", new SourceFile("src/a.cs", "hash")));
        layered.AddComponent(new Component("b", "B", "other", new SourceFile("src/b.cs", "hash")));
        layer.AddComponentType(layered);
        Assert.Throws<InvalidOperationException>(() => module.Validate());
    }

    [TestMethod]
    public void SourceFile_NormalizesPathOnConstructionAndWithExpressions()
    {
        var sourceFile = new SourceFile("src\\nested\\File.cs", "hash");

        Assert.AreEqual("src/nested/File.cs", sourceFile.RelativePath);
        Assert.AreEqual(
            "src/nested/File.cs",
            (sourceFile with { RelativePath = "src\\nested\\File.cs" }).RelativePath);
    }

    private static (IReadOnlyList<Module> Modules, Module Module, Layer Layer) CreateWorkspace()
    {
        var module = new Module("module", "Module");
        module.AddBoundaryBinding("boundary", "Boundary", "boundary");
        var layer = new Layer("layer", "Layer");
        module.AddLayer(layer);
        return ([module], module, layer);
    }

    private static ComponentType AddType(
        Layer layer,
        string id,
        string kind,
        string? filePathTemplate,
        ComponentTypeKey? baseComponentType,
        params ComponentPlaceholder[] placeholders)
    {
        var componentType = new ComponentType(id, id, kind, filePathTemplate, baseComponentType);
        componentType.ReplacePlaceholders(placeholders);
        layer.AddComponentType(componentType);
        return componentType;
    }

    private static ComponentTypeKey Uri(string componentTypeId) =>
        ComponentTypeKey.Create("module", "layer", componentTypeId);
}

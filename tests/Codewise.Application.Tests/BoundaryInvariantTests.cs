namespace Codewise.Application.Tests;

[TestClass]
public sealed class BoundaryInvariantTests
{
    [TestMethod]
    public void Catalog_AlwaysContainsReservedBoundariesAndRejectsAddingThem()
    {
        var catalog = new BoundaryCatalog();

        CollectionAssert.AreEquivalent(
            new[] { BoundaryIds.Shared, BoundaryIds.Composition },
            catalog.Boundaries.Select(boundary => boundary.Id).ToArray());

        Assert.Throws<InvalidOperationException>(() =>
            catalog.Add(new Boundary(BoundaryIds.Shared, "Another shared")));
        Assert.Throws<InvalidOperationException>(() =>
            catalog.Add(new Boundary(BoundaryIds.Composition, "Another composition")));
        Assert.Throws<InvalidOperationException>(() =>
            catalog.Update(BoundaryIds.Shared, "Renamed", []));
        Assert.Throws<InvalidOperationException>(() =>
            catalog.Remove(BoundaryIds.Composition));
    }

    [TestMethod]
    public void EffectiveDependencies_ApplySharedAndCompositionRules()
    {
        var catalog = new BoundaryCatalog();
        catalog.Add(new Boundary("a", "A"));
        catalog.Add(new Boundary("b", "B"));
        catalog.Update("a", "A", ["b"]);

        Assert.AreEqual(0, catalog.EffectiveDependencies(BoundaryIds.Shared).Count);
        CollectionAssert.AreEquivalent(
            new[] { BoundaryIds.Shared, "a", "b" },
            catalog.EffectiveDependencies(BoundaryIds.Composition)
                .Select(boundary => boundary.Id).ToArray());
        CollectionAssert.AreEquivalent(
            new[] { BoundaryIds.Shared, "b" },
            catalog.EffectiveDependencies("a").Select(boundary => boundary.Id).ToArray());
    }

    [TestMethod]
    public void Update_RejectsCyclesDuplicateAndReservedDependencies()
    {
        var catalog = new BoundaryCatalog();
        catalog.Add(new Boundary("a", "A"));
        catalog.Add(new Boundary("b", "B"));
        catalog.Add(new Boundary("c", "C"));

        catalog.Update("a", "A", ["b"]);
        catalog.Update("b", "B", ["c"]);

        Assert.Throws<InvalidOperationException>(() => catalog.Update("c", "C", ["a"]));
        Assert.Throws<InvalidOperationException>(() => catalog.Update("a", "A", ["a"]));
        Assert.Throws<InvalidOperationException>(() => catalog.Update("a", "A", ["b", "b"]));
        Assert.Throws<KeyNotFoundException>(() => catalog.Update("a", "A", ["missing"]));
        Assert.Throws<InvalidOperationException>(() =>
            catalog.Update("a", "A", [BoundaryIds.Shared]));
        Assert.Throws<InvalidOperationException>(() =>
            catalog.Update("a", "A", [BoundaryIds.Composition]));
    }

    [TestMethod]
    public void BoundaryHierarchy_AllowsRegularParentsAndRejectsInvalidParents()
    {
        var catalog = new BoundaryCatalog();
        catalog.Add(new Boundary("parent", "Parent"));
        catalog.Add(new Boundary("child", "Child", "parent"));
        Assert.AreEqual("parent", catalog.Find("child").ParentBoundaryId);

        Assert.Throws<KeyNotFoundException>(() => catalog.Add(
            new Boundary("missing-parent", "Missing parent", "missing")));
        Assert.Throws<InvalidOperationException>(() => catalog.Add(
            new Boundary("self-parent", "Self parent", "self-parent")));
        Assert.Throws<InvalidOperationException>(() => catalog.Update(
            "parent", "Parent", [], "child"));
        Assert.Throws<InvalidOperationException>(() => catalog.Add(
            new Boundary("reserved-child", "Reserved child", BoundaryIds.Shared)));
        Assert.Throws<InvalidOperationException>(() => catalog.Add(
            new Boundary(BoundaryIds.Shared, "Shared", "parent")));
    }

    [TestMethod]
    public void Validate_RejectsStoredDependenciesOnReservedBoundaries()
    {
        var catalog = new BoundaryCatalog();
        catalog.Find(BoundaryIds.Shared).AddDependency("regular");
        catalog.Add(new Boundary("regular", "Regular"));

        Assert.Throws<InvalidOperationException>(() => catalog.Validate());
    }

    [TestMethod]
    public void Validate_RejectsComponentsThatReferenceAnUnknownBinding()
    {
        var module = new Module("module", "Module");
        var layer = new Layer("layer", "Layer");
        var componentType = new ComponentType("type", "Type", "concrete", "src/{{ componentId }}.cs");
        componentType.AddComponent(new Component(
            "orphan", "Orphan", "missing", new SourceFile("src/orphan.cs", null)));
        layer.AddComponentType(componentType);
        module.AddLayer(layer);

        Assert.Throws<KeyNotFoundException>(() =>
            ArchitectureConsistency.Validate([module], new BoundaryCatalog()));
    }

    [TestMethod]
    public void ModuleBindings_RejectDuplicateTargetsAndProtectReservedBindings()
    {
        var module = new Module("module", "Module");
        module.AddBoundaryBinding("ordering", "Ordering", "ordering");

        Assert.Throws<InvalidOperationException>(() =>
            module.AddBoundaryBinding("ordering-alias", "Ordering alias", "ordering"));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateBoundaryBinding(BoundaryIds.Shared, BoundaryIds.Shared, "Renamed", "ordering"));
        Assert.Throws<InvalidOperationException>(() =>
            module.RemoveBoundaryBinding(BoundaryIds.Composition));
    }

    [TestMethod]
    public void ModuleBindings_RenameIdsAndKeepComponentsAttached()
    {
        var module = new Module("module", "Module");
        module.AddBoundaryBinding("ordering", "Ordering", "ordering");
        var layer = new Layer("layer", "Layer");
        var componentType = new ComponentType("type", "Type", "concrete", "src/{{ componentId }}.cs");
        var component = new Component(
            "component", "Component", "ordering", new SourceFile("src/component.cs", null));
        componentType.AddComponent(component);
        layer.AddComponentType(componentType);
        module.AddLayer(layer);

        module.UpdateBoundaryBinding("ordering", "sales", "Sales", "ordering");

        Assert.AreEqual("sales", component.BoundaryBindingId);
        Assert.AreEqual("Sales", module.FindBoundaryBinding("sales").Name);
        Assert.Throws<KeyNotFoundException>(() => module.FindBoundaryBinding("ordering"));
        module.Validate();
    }

    [TestMethod]
    public void ModuleBindings_ImplicitBindingsCanBeRenamedButNotUnbound()
    {
        var module = new Module("module", "Module");

        module.UpdateBoundaryBinding(
            BoundaryIds.Shared, "core", "Core", BoundaryIds.Shared);

        var sharedBinding = module.BoundaryBindings.Single(
            binding => binding.TargetBoundaryId == BoundaryIds.Shared);
        Assert.AreEqual("core", sharedBinding.Id);
        Assert.AreEqual("Core", sharedBinding.Name);
        module.Validate();

        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateBoundaryBinding("core", "core", "Core", "ordering"));
        Assert.Throws<InvalidOperationException>(() =>
            module.RemoveBoundaryBinding("core"));
    }

    [TestMethod]
    public void ModuleBindings_CannotBeRemovedWhileAComponentUsesThem()
    {
        var module = new Module("module", "Module");
        module.AddBoundaryBinding("ordering", "Ordering", "ordering");
        var layer = new Layer("layer", "Layer");
        var componentType = new ComponentType("type", "Type", "concrete", "src/{{ componentId }}.cs");
        componentType.AddComponent(new Component(
            "component", "Component", "ordering", new SourceFile("src/component.cs", null)));
        layer.AddComponentType(componentType);
        module.AddLayer(layer);

        Assert.Throws<InvalidOperationException>(() =>
            module.RemoveBoundaryBinding("ordering"));
    }
}


namespace Codewise.Application.Tests;

[TestClass]
public sealed class LayerInvariantTests
{
    [TestMethod]
    public void Module_AllowsAtMostOneBottomAndOneTopLayer()
    {
        var (_, module, _) = CreateWorkspace();
        module.AddLayer(new Layer("regular", "Regular"));
        module.AddLayer(new Layer("bottom", "Bottom", LayerKind.Bottom));
        module.AddLayer(new Layer("top", "Top", LayerKind.Top));

        Assert.Throws<InvalidOperationException>(() =>
            module.AddLayer(new Layer("second-bottom", "Second bottom", LayerKind.Bottom)));
        Assert.Throws<InvalidOperationException>(() =>
            module.AddLayer(new Layer("second-top", "Second top", LayerKind.Top)));
    }

    [TestMethod]
    public void BottomAndTopUniqueness_IsPerModule()
    {
        var first = new Module("first", "First");
        var second = new Module("second", "Second");
        first.AddLayer(new Layer("bottom", "Bottom", LayerKind.Bottom));
        first.AddLayer(new Layer("top", "Top", LayerKind.Top));
        second.AddLayer(new Layer("bottom", "Bottom", LayerKind.Bottom));
        second.AddLayer(new Layer("top", "Top", LayerKind.Top));

        ArchitectureConsistency.Validate([first, second], new BoundaryCatalog());
    }

    [TestMethod]
    public void UpdateLayer_RejectsDuplicateKindsCyclesAndInvalidDependencies()
    {
        var (_, module, _) = CreateWorkspace();
        module.AddLayer(new Layer("a", "A"));
        module.AddLayer(new Layer("b", "B"));
        module.AddLayer(new Layer("c", "C"));
        module.AddLayer(new Layer("bottom", "Bottom", LayerKind.Bottom));
        module.AddLayer(new Layer("top", "Top", LayerKind.Top));

        module.UpdateLayer("a", "A", LayerKind.Regular, ["b"]);
        module.UpdateLayer("b", "B", LayerKind.Regular, ["c"]);

        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("c", "C", LayerKind.Regular, ["a"]));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Regular, ["a"]));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Regular, ["b", "b"]));
        Assert.Throws<KeyNotFoundException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Regular, ["missing"]));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Regular, ["bottom"]));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Regular, ["top"]));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Bottom, []));
        Assert.Throws<InvalidOperationException>(() =>
            module.UpdateLayer("a", "A", LayerKind.Top, []));
    }

    [TestMethod]
    public void UpdateLayer_CleansIncomingDependenciesWhenBecomingBottomOrTop()
    {
        var (_, module, _) = CreateWorkspace();
        module.AddLayer(new Layer("bottom", "Bottom"));
        module.AddLayer(new Layer("top", "Top"));
        module.AddLayer(new Layer("dependent", "Dependent"));
        module.UpdateLayer("dependent", "Dependent", LayerKind.Regular, ["bottom", "top"]);

        module.UpdateLayer("bottom", "Bottom", LayerKind.Bottom, []);
        module.UpdateLayer("top", "Top", LayerKind.Top, []);

        Assert.AreEqual(LayerKind.Bottom, module.FindLayer("bottom").Kind);
        Assert.AreEqual(LayerKind.Top, module.FindLayer("top").Kind);
        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            module.FindLayer("dependent").Dependencies.ToArray());
    }

    [TestMethod]
    public void Validate_RejectsStoredDependenciesOnBottomOrTop()
    {
        var (_, module, _) = CreateWorkspace();
        var bottom = new Layer("bottom", "Bottom", LayerKind.Bottom);
        bottom.AddDependency("regular");
        module.AddLayer(bottom);
        module.AddLayer(new Layer("regular", "Regular"));

        Assert.Throws<InvalidOperationException>(() =>
            ArchitectureConsistency.Validate([module], new BoundaryCatalog()));
    }

    private static (IReadOnlyList<Module> Modules, Module Module, Layer Layer) CreateWorkspace()
    {
        var module = new Module("module", "Module");
        var layer = new Layer("layer", "Layer");
        module.AddLayer(layer);
        return ([module], module, layer);
    }
}

namespace Codewise.Application.Tests;

[TestClass]
public sealed class LayerManagementTests
{
    [TestMethod]
    public void Get_ExposesKindAndContractualDependencies()
    {
        using var project = new TemporaryProject();
        var service = new LayerService(TestArchitecture.CreateRepository(project.Root));

        var bottom = service.Create("module", "bottom", "Bottom", "bottom");
        _ = service.Create("module", "top", "Top", "top");
        var left = service.Create("module", "left", "Left", "regular");
        var right = service.Create("module", "right", "Right", "regular");
        service.Update("module", "left", "Left", "regular", ["right"]);

        Assert.AreEqual("bottom", bottom.Kind);
        Assert.AreEqual(0, bottom.Dependencies.Count);
        Assert.AreEqual(0, bottom.EffectiveDependencies.Count);

        var updatedTop = service.Get("module", "top");
        Assert.AreEqual("top", updatedTop.Kind);
        Assert.AreEqual(0, updatedTop.Dependencies.Count);
        CollectionAssert.AreEquivalent(
            new[] { "layer", "shared", "application", "bottom", "left", "right" },
            updatedTop.EffectiveDependencies.Select(dependency => dependency.Id).ToArray());

        var updatedLeft = service.Get("module", "left");
        CollectionAssert.AreEquivalent(
            new[] { "bottom", "right" },
            updatedLeft.EffectiveDependencies.Select(dependency => dependency.Id).ToArray());

        Assert.AreEqual("left", left.LayerId);
        Assert.AreEqual("right", right.LayerId);
    }

    [TestMethod]
    public void CreateAndUpdate_PersistKindAndDependencies()
    {
        using var project = new TemporaryProject();
        var service = new LayerService(TestArchitecture.CreateRepository(project.Root));

        service.Create("module", "bottom", "Bottom", "bottom");
        service.Create("module", "left", "Left", "regular");
        var updated = service.Update("module", "left", "Left updated", "regular", ["shared"]);

        Assert.AreEqual("left", updated.LayerId);
        Assert.AreEqual("Left updated", updated.Name);
        Assert.AreEqual("regular", updated.Kind);
        Assert.AreEqual("shared", updated.Dependencies.Single().Id);
        CollectionAssert.AreEquivalent(
            new[] { "bottom", "shared" },
            updated.EffectiveDependencies.Select(dependency => dependency.Id).ToArray());

        var reloaded = new LayerService(TestArchitecture.OpenRepository(project.Root))
            .Get("module", "left");
        Assert.AreEqual("Left updated", reloaded.Name);
        Assert.AreEqual("regular", reloaded.Kind);
        Assert.AreEqual("shared", reloaded.Dependencies.Single().Id);
    }

    [TestMethod]
    public void Create_DefaultsMissingOrBlankKindToRegular()
    {
        using var project = new TemporaryProject();
        var service = new LayerService(TestArchitecture.CreateRepository(project.Root));

        var missingKind = service.Create("module", "missing", "Missing kind", null);
        var blankKind = service.Create("module", "blank", "Blank kind", " ");

        Assert.AreEqual("regular", missingKind.Kind);
        Assert.AreEqual("regular", blankKind.Kind);
    }

    [TestMethod]
    public void Create_RejectsASecondBottomOrTop()
    {
        using var project = new TemporaryProject();
        var service = new LayerService(TestArchitecture.CreateRepository(project.Root));

        service.Create("module", "bottom", "Bottom", "bottom");
        service.Create("module", "top", "Top", "top");

        Assert.Throws<InvalidOperationException>(() =>
            service.Create("module", "another-bottom", "Another bottom", "bottom"));
        Assert.Throws<InvalidOperationException>(() =>
            service.Create("module", "another-top", "Another top", "top"));
    }

    [TestMethod]
    public void Update_CleansExplicitDependenciesWhenBecomingBottom()
    {
        using var project = new TemporaryProject();
        var service = new LayerService(TestArchitecture.CreateRepository(project.Root));

        service.Create("module", "left", "Left", "regular");
        service.Create("module", "right", "Right", "regular");
        service.Update("module", "left", "Left", "regular", ["right"]);

        service.Update("module", "right", "Right", "bottom", []);

        var left = service.Get("module", "left");
        Assert.AreEqual(0, left.Dependencies.Count);
        Assert.AreEqual("bottom", left.EffectiveDependencies.Single().Kind);
    }

    private sealed class LayerService(IArchitectureRepository repository)
    {
        private readonly CreateLayer _create = new(repository);
        private readonly GetLayer _get = new(repository);
        private readonly UpdateLayer _update = new(repository);

        public LayerDetails Create(string moduleId, string layerId, string name, string? kind) =>
            _create.Execute(new CreateLayerRequest(moduleId, layerId, name, kind));

        public LayerDetails Get(string moduleId, string layerId) =>
            _get.Execute(new GetLayerRequest(moduleId, layerId));

        public LayerDetails Update(
            string moduleId,
            string layerId,
            string name,
            string kind,
            IReadOnlyList<string>? dependencies = null) =>
            _update.Execute(new UpdateLayerRequest(moduleId, layerId, name, kind, dependencies));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-layer-tests-{Guid.NewGuid():N}");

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

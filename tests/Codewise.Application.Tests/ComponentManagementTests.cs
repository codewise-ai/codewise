
namespace Codewise.Application.Tests;

[TestClass]
public sealed class ComponentManagementTests
{
    [TestMethod]
    public void Get_ExposesBoundarySourceFileAndPlaceholderValues()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        var details = service.Get("module", "layer", "repository", "user-repository");

        Assert.AreEqual("module", details.ModuleId);
        Assert.AreEqual("layer", details.LayerId);
        Assert.AreEqual("repository", details.ComponentTypeId);
        Assert.AreEqual("user-repository", details.ComponentId);
        Assert.AreEqual("user-repository", details.Name);
        Assert.AreEqual("boundary", details.BoundaryId);
        Assert.AreEqual("boundary", details.BoundaryName);
        Assert.AreEqual("boundary", details.BoundaryTargetId);
        Assert.AreEqual("src/UserRepository.cs", details.SourcePath);
        Assert.AreEqual(0, details.PlaceholderValues.Count);
    }

    [TestMethod]
    public void Update_ChangesNameAndBoundaryAndPreservesTheSourceFile()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        var updated = service.Update(
            "module", "layer", "repository", "user-repository", "User repository", "internal");

        Assert.AreEqual("User repository", updated.Name);
        Assert.AreEqual("internal", updated.BoundaryId);
        Assert.AreEqual("internal", updated.BoundaryName);
        Assert.AreEqual("internal", updated.BoundaryTargetId);
        Assert.AreEqual("src/UserRepository.cs", updated.SourcePath);

        var reloaded = CreateService(project.Root, TestArchitecture.OpenRepository(project.Root))
            .Get("module", "layer", "repository", "user-repository");
        Assert.AreEqual("User repository", reloaded.Name);
        Assert.AreEqual("internal", reloaded.BoundaryId);
        Assert.AreEqual("src/UserRepository.cs", reloaded.SourcePath);
    }

    [TestMethod]
    public void Update_RejectsAnUnknownBoundary()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        Assert.Throws<KeyNotFoundException>(() =>
            service.Update("module", "layer", "repository", "user-repository", "User repository", "missing"));
    }

    [TestMethod]
    public void Update_RejectsAnEmptyName()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        Assert.Throws<ArgumentException>(() =>
            service.Update("module", "layer", "repository", "user-repository", "  ", "internal"));
    }

    [TestMethod]
    public void PlaceholderValue_CanBeCreatedReadAndUpdated()
    {
        using var project = new TemporaryProject();
        var (get, set) = CreatePlaceholderService(project.Root);
        var key = PlaceholderValueKey.Create(ComponentKey.Create("module", "layer", "repository", "user-repository"), "db-connection");

        var empty = get.Execute(new GetPlaceholderValueRequest(key));
        Assert.IsNull(empty!.Content);
        Assert.IsNull(empty.Sha256);

        var created = set.Execute(new SetPlaceholderValueRequest(
            key, new SpecificationUpdate("Server=localhost;Database=orders", null)));

        Assert.AreEqual("db-connection", created.PlaceholderId);
        Assert.AreEqual("Server=localhost;Database=orders\n", created.Content);
        Assert.IsFalse(string.IsNullOrWhiteSpace(created.Sha256));

        var read = get.Execute(new GetPlaceholderValueRequest(key));
        Assert.AreEqual(created.Content, read!.Content);
        Assert.AreEqual(created.Sha256, read.Sha256);

        var updated = set.Execute(new SetPlaceholderValueRequest(
            key, new SpecificationUpdate("Server=localhost;Database=invoices", created.Sha256)));
        Assert.AreEqual("Server=localhost;Database=invoices\n", updated.Content);
        Assert.AreNotEqual(created.Sha256, updated.Sha256);
    }

    [TestMethod]
    public void PlaceholderValue_RejectsAStaleHash()
    {
        using var project = new TemporaryProject();
        var (_, set) = CreatePlaceholderService(project.Root);
        var key = PlaceholderValueKey.Create(ComponentKey.Create("module", "layer", "repository", "user-repository"), "db-connection");
        _ = set.Execute(new SetPlaceholderValueRequest(key, new SpecificationUpdate("connection", null)));

        Assert.Throws<SpecificationAssetConflictException>(() =>
            set.Execute(new SetPlaceholderValueRequest(key, new SpecificationUpdate("changed", new string('0', 64)))));
    }

    [TestMethod]
    public void PlaceholderValue_RejectsAnUndeclaredPlaceholder()
    {
        using var project = new TemporaryProject();
        var (get, _) = CreatePlaceholderService(project.Root);

        Assert.Throws<KeyNotFoundException>(() => get.Execute(new GetPlaceholderValueRequest(
            PlaceholderValueKey.Create(ComponentKey.Create("module", "layer", "repository", "user-repository"), "missing"))));
    }

    private static ComponentService CreateService(
        string root,
        JsonArchitectureRepository? repository = null) =>
        new(repository ?? TestArchitecture.CreateRepository(root));

    private sealed class ComponentService(IModuleRepository repository)
    {
        private readonly GetComponent _get = new(repository);
        private readonly UpdateComponent _update = new(repository);

        public ComponentDetails Get(
            string moduleId, string layerId, string componentTypeId, string componentId) =>
            _get.Execute(new GetComponentRequest(moduleId, layerId, componentTypeId, componentId));

        public ComponentDetails Update(
            string moduleId,
            string layerId,
            string componentTypeId,
            string componentId,
            string name,
            string boundaryBindingId) =>
            _update.Execute(new UpdateComponentRequest(
                moduleId, layerId, componentTypeId, componentId, name, boundaryBindingId));
    }

    private static (GetPlaceholderValue Get, SetPlaceholderValue Set)
        CreatePlaceholderService(string root)
    {
        var repository = TestArchitecture.CreateRepository(root);
        var format = new YamlPlaceholderValueFormat();
        var binder = new PlaceholderValueBinder();
        var valueStore = new PlaceholderValueStore(
            Path.Combine(root, "specifications"));
        return (
            new GetPlaceholderValue(repository, format, valueStore),
            new SetPlaceholderValue(repository, format, binder, valueStore));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-component-tests-{Guid.NewGuid():N}");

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

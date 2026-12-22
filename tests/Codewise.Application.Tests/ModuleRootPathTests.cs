using Codewise.Application;
using Codewise.Application.SoftwareArchitecture.Usecases;
using Codewise.Infrastructure.SoftwareArchitecture;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ModuleRootPathTests
{
    [TestMethod]
    public void Parse_NormalizesAndDefaultsToTheWorkspaceRoot()
    {
        Assert.AreEqual(".", ModuleRootPath.Create(null).Value);
        Assert.AreEqual(".", ModuleRootPath.Create("   ").Value);
        Assert.AreEqual(".", ModuleRootPath.Create(".").Value);
        Assert.AreEqual(".", ModuleRootPath.Create("./").Value);
        Assert.AreEqual("apps/web", ModuleRootPath.Create(" .\\apps//web/ ").Value);
        Assert.AreEqual("src/backend", ModuleRootPath.Create("src/./backend").Value);
    }

    [TestMethod]
    public void Parse_RejectsAbsoluteAndWorkspaceEscapingPaths()
    {
        Assert.ThrowsExactly<ArgumentException>(() => ModuleRootPath.Create("/abs/path"));
        Assert.ThrowsExactly<ArgumentException>(() => ModuleRootPath.Create(@"C:\abs\path"));
        Assert.ThrowsExactly<ArgumentException>(() => ModuleRootPath.Create("../outside"));
        Assert.ThrowsExactly<ArgumentException>(() => ModuleRootPath.Create("apps/../../outside"));
        Assert.ThrowsExactly<ArgumentException>(() => ModuleRootPath.Create("apps/[x]"));
    }

    [TestMethod]
    public void CreateModule_StoresRootPathAndRoundTrips()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var create = new CreateModule(repository, repository);

        var created = create.Execute(new CreateModuleRequest(
            "rooted",
            "Rooted",
            RootPath: "./apps//web/"));

        Assert.AreEqual("apps/web", created.RootPath);
        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .Load()
            .FindModule("rooted");
        Assert.AreEqual("apps/web", reloaded.RootPath.Value);
    }

    [TestMethod]
    public void UpdateModuleRoot_PersistsAndRejectsMovingAModuleWithComponents()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var create = new CreateModule(repository, repository);
        create.Execute(new CreateModuleRequest("empty", "Empty"));
        var update = new UpdateModuleRoot(repository);

        var updated = update.Execute(new UpdateModuleRootRequest("empty", "apps/empty"));

        Assert.AreEqual("apps/empty", updated.RootPath);
        Assert.AreEqual("apps/empty",
            TestArchitecture.OpenRepository(project.Root).Load().FindModule("empty").RootPath.Value);

        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => update.Execute(new UpdateModuleRootRequest("module", "apps/moved")));
        StringAssert.Contains(exception.Message, "still has components");
        Assert.AreEqual(".",
            TestArchitecture.OpenRepository(project.Root).Load().FindModule("module").RootPath.Value);
    }

    [TestMethod]
    public void Renderer_PrefixesModuleRootAndRejectsPathsEscapingIt()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        new CreateModule(repository, repository).Execute(new CreateModuleRequest(
            "rooted", "Rooted", RootPath: "apps/web"));

        var module = repository.LoadModule("rooted");
        var layer = new Layer("ui", "UI");
        layer.AddComponentType(new ComponentType(
            "widget", "Widget", "concrete", "src/{{ componentId }}.cs"));
        layer.AddComponentType(new ComponentType(
            "escape", "Escape", "concrete", "../outside/{{ componentId }}.cs"));
        module.AddLayer(layer);
        repository.Save(module);

        var renderer = new DomainComponentTemplateRenderer(
            repository,
            TestArchitecture.OpenBoundaryRepository(project.Root),
            new ComponentTypeTemplateStore(project.Root),
            new FileSystemProjectSourceFileReader(project.Root));

        var rendered = renderer.RenderComponentTemplate(
            "rooted", "ui", "widget", "home", "Home",
            new Dictionary<string, object?>());
        Assert.IsTrue(rendered.IsValid, string.Join(" | ", rendered.Errors));
        Assert.AreEqual("apps/web/src/home.cs", rendered.RelativePath);

        var escaped = renderer.RenderComponentTemplate(
            "rooted", "ui", "escape", "home", "Home",
            new Dictionary<string, object?>());
        Assert.IsFalse(escaped.IsValid);
        StringAssert.Contains(string.Join(" ", escaped.Errors), "escapes the module root");
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-module-root-tests-{Guid.NewGuid():N}");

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

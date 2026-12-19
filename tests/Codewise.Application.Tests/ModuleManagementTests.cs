namespace Codewise.Application.Tests;

[TestClass]
public sealed class ModuleManagementTests
{
    [TestMethod]
    public void Create_PersistsAnEmptyModule()
    {
        using var project = new TemporaryProject();
        var create = new CreateModule(TestArchitecture.CreateRepository(project.Root));

        var created = create.Execute(new CreateModuleRequest("new-module", "New module"));

        Assert.AreEqual("new-module", created.ArchitectureId);
        Assert.AreEqual("New module", created.Name);

        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .Load()
            .Single(module => module.Id == "new-module");
        Assert.AreEqual("New module", reloaded.Name);
        Assert.AreEqual(0, reloaded.Layers.Count);
        Assert.AreEqual(0, reloaded.CapabilityTypes.Count);
    }

    [TestMethod]
    public void Create_RejectsDuplicateModuleId()
    {
        using var project = new TemporaryProject();
        var create = new CreateModule(TestArchitecture.CreateRepository(project.Root));
        create.Execute(new CreateModuleRequest("new-module", "New module"));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => create.Execute(new CreateModuleRequest("new-module", "New module again")));
    }

    [TestMethod]
    public void Create_RequiresAName()
    {
        using var project = new TemporaryProject();
        var create = new CreateModule(TestArchitecture.CreateRepository(project.Root));

        Assert.ThrowsExactly<ArgumentException>(
            () => create.Execute(new CreateModuleRequest("new-module", " ")));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-module-tests-{Guid.NewGuid():N}");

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

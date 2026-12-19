namespace Codewise.Application.Tests;

[TestClass]
public sealed class CapabilityTypeManagementTests
{
    [TestMethod]
    public void Create_PersistsAnEmptyCapabilityType()
    {
        using var project = new TemporaryProject();
        var create = new CreateCapabilityType(TestArchitecture.CreateRepository(project.Root));

        var created = create.Execute(
            new CreateCapabilityTypeRequest("module", "reporting", "Reporting"));

        Assert.AreEqual("module", created.ArchitectureId);
        Assert.AreEqual("reporting", created.CapabilityTypeId);
        Assert.AreEqual("Reporting", created.Name);

        var module = TestArchitecture.OpenRepository(project.Root).LoadModule("module");
        var capabilityType = module.CapabilityTypes.Single(item => item.Id == "reporting");
        Assert.AreEqual("Reporting", capabilityType.Name);
        Assert.AreEqual(0, capabilityType.Slots.Count);
        Assert.AreEqual(0, capabilityType.Capabilities.Count);
    }

    [TestMethod]
    public void Create_RejectsDuplicateCapabilityTypeId()
    {
        using var project = new TemporaryProject();
        var create = new CreateCapabilityType(TestArchitecture.CreateRepository(project.Root));
        create.Execute(new CreateCapabilityTypeRequest("module", "reporting", "Reporting"));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => create.Execute(new CreateCapabilityTypeRequest("module", "reporting", "Again")));
    }

    [TestMethod]
    public void Create_RejectsUnknownModule()
    {
        using var project = new TemporaryProject();
        var create = new CreateCapabilityType(TestArchitecture.CreateRepository(project.Root));

        Assert.ThrowsExactly<KeyNotFoundException>(
            () => create.Execute(new CreateCapabilityTypeRequest("missing", "reporting", "Reporting")));
    }

    [TestMethod]
    public void Create_RequiresAName()
    {
        using var project = new TemporaryProject();
        var create = new CreateCapabilityType(TestArchitecture.CreateRepository(project.Root));

        Assert.ThrowsExactly<ArgumentException>(
            () => create.Execute(new CreateCapabilityTypeRequest("module", "reporting", " ")));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-capability-type-tests-{Guid.NewGuid():N}");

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

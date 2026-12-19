namespace Codewise.Application.Tests;

[TestClass]
public sealed class CapabilitySlotManagementTests
{
    private const string RepositoryTypeKey = "module/layer/repository";

    [TestMethod]
    public void Create_PersistsASlotOnTheCapabilityType()
    {
        using var project = new TemporaryProject();
        var create = Create(TestArchitecture.CreateRepository(project.Root), project.Root);

        var slot = create.Execute(new CreateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey));

        Assert.AreEqual("audit", slot.SlotId);
        Assert.IsTrue(slot.Optional);
        Assert.AreEqual(RepositoryTypeKey, slot.ComponentTypeKey);

        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("repository-access")
            .FindSlot("audit");
        Assert.IsTrue(reloaded.Optional);
        Assert.AreEqual(RepositoryTypeKey, reloaded.ComponentTypeId);
    }

    [TestMethod]
    public void Create_RejectsDuplicateSlotId()
    {
        using var project = new TemporaryProject();
        var create = Create(TestArchitecture.CreateRepository(project.Root), project.Root);

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            create.Execute(new CreateCapabilitySlotRequest(
                "module", "repository-access", "repository", true, RepositoryTypeKey)));
    }

    [TestMethod]
    public void Create_RejectsUnknownComponentType()
    {
        using var project = new TemporaryProject();
        var create = Create(TestArchitecture.CreateRepository(project.Root), project.Root);

        Assert.ThrowsExactly<KeyNotFoundException>(() =>
            create.Execute(new CreateCapabilitySlotRequest(
                "module", "repository-access", "audit", true, "module/layer/missing")));
    }

    [TestMethod]
    public void Update_ChangesOptionalAndRequiredType()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var store = Store(project.Root);
        var create = Create(repository, project.Root);
        var update = new UpdateCapabilitySlot(
            repository, TestPlaceholderValues.Format, new PlaceholderValueBinder(), store);
        create.Execute(new CreateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey));

        var updated = update.Execute(new UpdateCapabilitySlotRequest(
            "module", "repository-access", "audit", false, RepositoryTypeKey));

        Assert.IsFalse(updated.Optional);
        Assert.AreEqual(RepositoryTypeKey, updated.ComponentTypeKey);

        var reloaded = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("repository-access")
            .FindSlot("audit");
        Assert.IsFalse(reloaded.Optional);
    }

    [TestMethod]
    public void Delete_RemovesAnEmptySlot()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var create = Create(repository, project.Root);
        var delete = new DeleteCapabilitySlot(repository, Store(project.Root));
        create.Execute(new CreateCapabilitySlotRequest(
            "module", "repository-access", "audit", true, RepositoryTypeKey));

        delete.Execute(new DeleteCapabilitySlotRequest(
            "module", "repository-access", "audit"));

        var capabilityType = TestArchitecture.OpenRepository(project.Root)
            .LoadModule("module")
            .FindCapabilityType("repository-access");
        Assert.IsFalse(capabilityType.Slots.Any(slot => slot.Id == "audit"));
    }

    [TestMethod]
    public void Delete_RejectsASlotFilledByACapability()
    {
        using var project = new TemporaryProject();
        var delete = new DeleteCapabilitySlot(
            TestArchitecture.CreateRepository(project.Root), Store(project.Root));

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            delete.Execute(new DeleteCapabilitySlotRequest(
                "module", "repository-access", "repository")));
    }

    private static CreateCapabilitySlot Create(IArchitectureRepository repository, string root) =>
        new(
            repository,
            TestPlaceholderValues.Format,
            new PlaceholderValueBinder(),
            Store(root));

    private static PlaceholderValueStore Store(string root) =>
        new(
            Path.Combine(root, "specifications"),
            root);

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-capability-slot-tests-{Guid.NewGuid():N}");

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

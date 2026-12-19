
namespace Codewise.Application.Tests;

[TestClass]
public sealed class SpecificationUseCaseTests
{
    [TestMethod]
    public void AnyModelItemSpecificationIsReadAndWrittenByItsModelKey()
    {
        using var project = new TemporaryProject();
        var storage = new ModelItemSpecificationStore(project.Root);
        var get = new GetSpecification(storage);
        var set = new SetSpecification(storage);
        var key = ComponentTypeKey.Create("module", "layer", "repository").ToStorageKey();

        var absent = get.Execute(new GetSpecificationRequest(key));
        Assert.IsTrue(absent.IsSuccess);
        Assert.IsNull(absent.Value);

        var createdSha = set.Execute(new SetSpecificationRequest(
            key, new SpecificationUpdate("# Repository\n", null)));
        Assert.IsTrue(createdSha.IsSuccess);
        var created = get.Execute(new GetSpecificationRequest(key));
        Assert.IsNotNull(created.Value);
        Assert.AreEqual("# Repository\n", created.Value!.Content);
        Assert.AreEqual(createdSha.Value, created.Value.Sha256);

        var updatedSha = set.Execute(new SetSpecificationRequest(
            key, new SpecificationUpdate("# Repository\nUpdated.\n", created.Value.Sha256)));
        Assert.IsTrue(updatedSha.IsSuccess);
        Assert.AreNotEqual(createdSha.Value, updatedSha.Value);

        var stale = set.Execute(new SetSpecificationRequest(
            key, new SpecificationUpdate("# Repository\n", created.Value.Sha256)));
        Assert.IsFalse(stale.IsSuccess);
        Assert.AreEqual("conflict", stale.Error!.Subject);
    }

    [TestMethod]
    public void CreateOnAnExistingSpecificationIsAConflict()
    {
        using var project = new TemporaryProject();
        var storage = new ModelItemSpecificationStore(project.Root);
        var set = new SetSpecification(storage);
        var key = ModuleKey.Create("module").ToStorageKey();

        _ = set.Execute(new SetSpecificationRequest(key, new SpecificationUpdate("# Module\n", null)));

        var conflict = set.Execute(new SetSpecificationRequest(key, new SpecificationUpdate("# Module\n", null)));
        Assert.IsFalse(conflict.IsSuccess);
        Assert.AreEqual("conflict", conflict.Error!.Subject);
    }

    [TestMethod]
    public void ComponentAndPlaceholderValueSpecificationsUseTheirFullModelKey()
    {
        using var project = new TemporaryProject();
        var storage = new ModelItemSpecificationStore(project.Root);
        var get = new GetSpecification(storage);
        var set = new SetSpecification(storage);
        var componentType = ComponentTypeKey.Create("module", "layer", "repository");
        var component = ComponentKey.Create("module", "layer", "repository", "user-repository");
        var componentKey = component.ToStorageKey(componentType);
        var valueKey = PlaceholderValueKey.Create(component, "db-connection").ToStorageKey();

        _ = set.Execute(new SetSpecificationRequest(
            componentKey, new SpecificationUpdate("# Component\n", null)));
        _ = set.Execute(new SetSpecificationRequest(
            valueKey, new SpecificationUpdate("# Value\n", null)));

        Assert.AreEqual("# Component\n",
            get.Execute(new GetSpecificationRequest(componentKey)).Value!.Content);
        Assert.AreEqual("# Value\n",
            get.Execute(new GetSpecificationRequest(valueKey)).Value!.Content);
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-tests-{Guid.NewGuid():N}");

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

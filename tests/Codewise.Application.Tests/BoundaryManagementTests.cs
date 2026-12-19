namespace Codewise.Application.Tests;

[TestClass]
public sealed class BoundaryManagementTests
{
    [TestMethod]
    public void Get_ExposesReservedBoundariesAndEffectiveDependencies()
    {
        using var project = new TemporaryProject();
        var useCase = new GetBoundary(TestArchitecture.CreateBoundaryRepository(project.Root));

        var shared = useCase.Execute(new GetBoundaryRequest(BoundaryIds.Shared));
        Assert.AreEqual(0, shared.Dependencies.Count);
        Assert.AreEqual(0, shared.EffectiveDependencies.Count);

        var composition = useCase.Execute(new GetBoundaryRequest(BoundaryIds.Composition));
        Assert.AreEqual(0, composition.Dependencies.Count);
        CollectionAssert.AreEquivalent(
            new[] { BoundaryIds.Shared, "boundary", "internal", "external", "billing-boundary" },
            composition.EffectiveDependencies.Select(dependency => dependency.Id).ToArray());

        var regular = useCase.Execute(new GetBoundaryRequest("boundary"));
        Assert.AreEqual(BoundaryIds.Shared, regular.EffectiveDependencies.Single().Id);
    }

    [TestMethod]
    public void CreateAndUpdate_PersistDependencies()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateBoundaryRepository(project.Root);
        var createBoundary = new CreateBoundary(repository);
        var updateBoundary = new UpdateBoundary(repository);

        createBoundary.Execute(new CreateBoundaryRequest("left", "Left"));
        createBoundary.Execute(new CreateBoundaryRequest("right", "Right"));
        var updated = updateBoundary.Execute(
            new UpdateBoundaryRequest("left", "Left updated", ["right"]));

        Assert.AreEqual("left", updated.BoundaryId);
        Assert.AreEqual("Left updated", updated.Name);
        Assert.AreEqual("right", updated.Dependencies.Single().Id);
        CollectionAssert.AreEquivalent(
            new[] { BoundaryIds.Shared, "right" },
            updated.EffectiveDependencies.Select(dependency => dependency.Id).ToArray());

        var reloaded = new GetBoundary(TestArchitecture.OpenBoundaryRepository(project.Root))
            .Execute(new GetBoundaryRequest("left"));
        Assert.AreEqual("Left updated", reloaded.Name);
        Assert.AreEqual("right", reloaded.Dependencies.Single().Id);
    }

    [TestMethod]
    public void Create_RejectsReservedBoundaryIds()
    {
        using var project = new TemporaryProject();
        var useCase = new CreateBoundary(TestArchitecture.CreateBoundaryRepository(project.Root));

        Assert.Throws<InvalidOperationException>(() =>
            useCase.Execute(new CreateBoundaryRequest(BoundaryIds.Shared, "Another shared")));
        Assert.Throws<InvalidOperationException>(() =>
            useCase.Execute(new CreateBoundaryRequest(BoundaryIds.Composition, "Another composition")));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-boundary-tests-{Guid.NewGuid():N}");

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

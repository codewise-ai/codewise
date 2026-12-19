using Codewise.Application;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ComponentTypeSampleTests
{
    [TestMethod]
    public void SetAndGet_RoundTripsTheLocalSample()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var samples = new ComponentTypeSampleStore(project.Root);
        var get = new GetComponentTypeSample(repository, samples);
        var set = new SetComponentTypeSample(repository, samples);
        var key = ComponentTypeKey.Create("module", "layer", "repository");

        Assert.IsNull(get.Execute(new GetComponentTypeSampleRequest(key)));

        const string content = "# Repository sample\n\nclass UserRepository { }\n";
        var sha = set.Execute(new SetComponentTypeSampleRequest(
            key,
            new SpecificationUpdate(content, null)));

        var asset = get.Execute(new GetComponentTypeSampleRequest(key));
        Assert.IsNotNull(asset);
        Assert.AreEqual(content, asset.Content);
        Assert.AreEqual(sha, asset.Sha256);
        Assert.IsTrue(File.Exists(Path.Combine(
            project.Root, "specifications", "module", "layer", "repository", "sample.txt")));
    }

    [TestMethod]
    public void Set_RejectsStaleWrites()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var samples = new ComponentTypeSampleStore(project.Root);
        var set = new SetComponentTypeSample(repository, samples);
        var key = ComponentTypeKey.Create("module", "layer", "repository");

        var sha = set.Execute(new SetComponentTypeSampleRequest(
            key,
            new SpecificationUpdate("first", null)));

        Assert.Throws<SpecificationAssetConflictException>(() =>
            set.Execute(new SetComponentTypeSampleRequest(
                key,
                new SpecificationUpdate("stale", new string('0', 64)))));

        var updated = set.Execute(new SetComponentTypeSampleRequest(
            key,
            new SpecificationUpdate("second", sha)));
        Assert.AreEqual("second", samples.Read(key).Content);
        Assert.AreEqual(updated, samples.Read(key).Sha256);
    }

    [TestMethod]
    public void SampleIsLocalAndNeverInherited()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var samples = new ComponentTypeSampleStore(project.Root);
        var get = new GetComponentTypeSample(repository, samples);
        var set = new SetComponentTypeSample(repository, samples);
        var baseKey = ComponentTypeKey.Create("module", "layer", "persistence");
        var derivedKey = ComponentTypeKey.Create("module", "layer", "repository");

        set.Execute(new SetComponentTypeSampleRequest(
            baseKey,
            new SpecificationUpdate("base sample", null)));

        Assert.IsNull(get.Execute(new GetComponentTypeSampleRequest(derivedKey)));

        set.Execute(new SetComponentTypeSampleRequest(
            derivedKey,
            new SpecificationUpdate("derived sample", null)));

        Assert.AreEqual(
            "derived sample",
            get.Execute(new GetComponentTypeSampleRequest(derivedKey))!.Content);
    }

    [TestMethod]
    public void SampleDoesNotAffectCompletion()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var templates = new ComponentTypeTemplateStore(project.Root);
        new CreateComponentType(repository, templates, new ScribanTemplateValidator())
            .Execute(new CreateComponentTypeRequest(
                "module", "layer", "draft", "Draft", "concrete", RequiresTemplate: true));

        var key = ComponentTypeKey.Create("module", "layer", "draft");
        var samples = new ComponentTypeSampleStore(project.Root);
        var getType = new GetComponentType(repository, templates);

        Assert.IsTrue(getType.Execute(
            new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);

        new SetComponentTypeSample(repository, samples)
            .Execute(new SetComponentTypeSampleRequest(
                key,
                new SpecificationUpdate("class DraftSample { }", null)));

        Assert.IsTrue(getType.Execute(
            new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);
    }

    [TestMethod]
    public void SampleIsPlainTextAndSkipsScribanValidation()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var samples = new ComponentTypeSampleStore(project.Root);
        var key = ComponentTypeKey.Create("module", "layer", "repository");
        const string content = "class Broken { {{ this is not a valid Scriban template }} }";

        new SetComponentTypeSample(repository, samples)
            .Execute(new SetComponentTypeSampleRequest(
                key,
                new SpecificationUpdate(content, null)));

        Assert.AreEqual(
            content,
            new GetComponentTypeSample(repository, samples)
                .Execute(new GetComponentTypeSampleRequest(key))!.Content);
    }

    [TestMethod]
    public void Sample_RejectsUnknownComponentTypes()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var samples = new ComponentTypeSampleStore(project.Root);
        var key = ComponentTypeKey.Create("module", "layer", "missing");

        Assert.Throws<KeyNotFoundException>(() =>
            new GetComponentTypeSample(repository, samples)
                .Execute(new GetComponentTypeSampleRequest(key)));
        Assert.Throws<KeyNotFoundException>(() =>
            new SetComponentTypeSample(repository, samples)
                .Execute(new SetComponentTypeSampleRequest(
                    key,
                    new SpecificationUpdate("sample", null))));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), $"codewise-sample-{Guid.NewGuid():N}");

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


namespace Codewise.Application.Tests;

[TestClass]
public sealed class ComponentTypeCompletionTests
{
    [TestMethod]
    public void Create_MinimalTypeIsCompleteWhenTemplateIsNotRequired()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateWorkspace(project);

        var created = new CreateComponentType(
                repository, storage, new ScribanTemplateValidator())
            .Execute(new CreateComponentTypeRequest("module", "layer", "draft", "Draft", "concrete"));

        Assert.IsFalse(created.IsIncomplete);
        Assert.IsFalse(repository.Load().FindModule("module").FindComponentType("layer", "draft").IsIncomplete);
    }

    [TestMethod]
    public void Create_TypeRequiringTemplateStartsIncomplete()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateWorkspace(project);

        var created = new CreateComponentType(
                repository, storage, new ScribanTemplateValidator())
            .Execute(new CreateComponentTypeRequest(
                "module", "layer", "draft", "Draft", "concrete", RequiresTemplate: true));

        Assert.IsTrue(created.IsIncomplete);
        Assert.IsTrue(repository.Load().FindModule("module").FindComponentType("layer", "draft").IsIncomplete);
    }

    [TestMethod]
    public void SavingPathAndContentTemplatesMakesTypeCompleteAndPersists()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateWorkspace(project);
        new CreateComponentType(repository, storage, new ScribanTemplateValidator())
            .Execute(new CreateComponentTypeRequest(
                "module", "layer", "draft", "Draft", "concrete", RequiresTemplate: true));

        var templates = CreateTemplateService(project, repository, storage);
        Assert.IsTrue(templates.UpdateComponentTypePathTemplate(
            "module", "layer", "draft", "src/{{ componentId }}.cs").IsValid);
        var context = templates.GetComponentTypeContext("module", "layer", "draft");
        Assert.IsTrue(templates.UpdateComponentTypeTemplate(
            "module", "layer", "draft", "class {{ componentName }} { }", context.ContentTemplate!.Sha256).IsValid);

        var management = new GetComponentType(repository, storage);
        Assert.IsFalse(management.Execute(
            new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);

        var reloaded = TestArchitecture.OpenRepository(project.Root);
        Assert.IsFalse(new GetComponentType(reloaded, storage)
            .Execute(new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);
    }

    [TestMethod]
    public void ClearingContentTemplateMakesTypeIncompleteAgain()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateWorkspace(project);
        new CreateComponentType(repository, storage, new ScribanTemplateValidator())
            .Execute(new CreateComponentTypeRequest(
                "module", "layer", "draft", "Draft", "concrete",
                ContentTemplate: "class {{ componentName }} { }",
                RequiresTemplate: true));

        var management = new GetComponentType(repository, storage);
        Assert.IsFalse(management.Execute(
            new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);

        var templates = CreateTemplateService(project, repository, storage);
        var context = templates.GetComponentTypeContext("module", "layer", "draft");
        Assert.IsTrue(templates.UpdateComponentTypeTemplate(
            "module", "layer", "draft", "   ", context.ContentTemplate!.Sha256).IsValid);

        Assert.IsTrue(management.Execute(
            new GetComponentTypeRequest("module", "layer", "draft")).IsIncomplete);
    }

    private static (JsonArchitectureRepository Repository, ComponentTypeTemplateStore Storage)
        CreateWorkspace(TemporaryProject project)
    {
        var repository = TestArchitecture.CreateRepository(project.Root);
        return (repository, new ComponentTypeTemplateStore(project.Root));
    }

    private static TemplateAssetService CreateTemplateService(
        TemporaryProject project,
        JsonArchitectureRepository repository,
        IComponentTypeTemplateStore storage) =>
        new(
            repository,
            repository,
            storage,
            new DomainComponentTemplateRenderer(
                repository,
                TestArchitecture.CreateBoundaryRepository(project.Root),
                new ComponentTypeTemplateStore(project.Root),
                new FileSystemProjectSourceFileReader(project.Root)),
            new ScribanTemplateValidator(),
            new Sha256ContentHash());

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-completion-{Guid.NewGuid():N}");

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


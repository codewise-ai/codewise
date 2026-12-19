using Codewise.Application;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ComponentTypeManagementTests
{
    [TestMethod]
    public void Get_ReturnsDeclaredAndEffectiveComponentTypeDetails()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        var details = service.Get("module", "layer", "repository");

        Assert.AreEqual("module", details.ArchitectureId);
        Assert.AreEqual("layer", details.LayerId);
        Assert.AreEqual("repository", details.ComponentTypeId);
        Assert.AreEqual("repository", details.Name);
        Assert.AreEqual("concrete", details.Kind);
        Assert.IsNull(details.FilePathTemplate);
        Assert.AreEqual("module/layer/persistence", details.BaseComponentTypeKey);
        Assert.AreEqual("db-connection", details.Placeholders.Single().Id);
        Assert.AreEqual("db-connection", details.EffectivePlaceholders.Single().Id);
        Assert.AreEqual("src/{{ componentId }}.cs", details.EffectiveFilePathTemplate);
        Assert.AreEqual(1, details.ComponentCount);
        Assert.AreEqual("persistence", details.FilePathTemplateInheritedFrom);
        Assert.IsNull(details.ContentTemplateInheritedFrom);
    }

    [TestMethod]
    public void Update_PersistsMetadataBaseTypeAndPlaceholders()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        var updated = service.Update(
            "module", "layer", "repository", "Order Repository", "abstract",
            null,
            [
                new DeclaredPlaceholder("db-connection", "Connection string", "text"),
                new DeclaredPlaceholder("schema", "Schema", "text")
            ]);

        Assert.AreEqual("Order Repository", updated.Name);
        Assert.AreEqual("abstract", updated.Kind);
        Assert.IsNull(updated.BaseComponentTypeKey);
        CollectionAssert.AreEquivalent(
            new[] { "db-connection", "schema" },
            updated.Placeholders.Select(item => item.Id).ToArray());

        var reloaded = CreateService(project.Root, TestArchitecture.OpenRepository(project.Root))
            .Get("module", "layer", "repository");
        Assert.AreEqual("Order Repository", reloaded.Name);
        Assert.AreEqual("abstract", reloaded.Kind);
        Assert.IsNull(reloaded.BaseComponentTypeKey);
        CollectionAssert.AreEquivalent(
            new[] { "db-connection", "schema" },
            reloaded.Placeholders.Select(item => item.Id).ToArray());
    }

    [TestMethod]
    public void Update_PersistsThePlaceholderShapeThroughTheModel()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        var updated = service.Update(
            "module", "layer", "repository", "Repository", "concrete",
            null,
            [
                new DeclaredPlaceholder(
                    "entities", "Entities", "record", Many: true,
                    [
                        new DeclaredField("name", "text"),
                        new DeclaredField("count", "number", Required: false)
                    ])
            ]);

        var shape = updated.EffectivePlaceholders.Single();
        Assert.AreEqual("record", shape.ValueType);
        Assert.IsTrue(shape.Many);
        Assert.AreEqual("name", shape.Fields![0].Id);
        Assert.AreEqual(true, shape.Fields[0].Required);
        Assert.IsNull(shape.Fields[0].Name);
        Assert.AreEqual("count", shape.Fields[1].Id);

        var reloaded = CreateService(project.Root, TestArchitecture.OpenRepository(project.Root))
            .Get("module", "layer", "repository");

        var reloadedShape = reloaded.EffectivePlaceholders.Single();
        Assert.AreEqual("record", reloadedShape.ValueType);
        Assert.IsTrue(reloadedShape.Many);
        var fields = reloadedShape.Fields!;
        CollectionAssert.AreEqual(
            new[] { "name", "count" },
            fields.Select(field => field.Id).ToArray());
        Assert.AreEqual(false, fields[1].Required);
    }

    [TestMethod]
    public void Update_RejectsSelfAndDescendantInheritance()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        Assert.Throws<InvalidOperationException>(() => service.Update(
            "module", "layer", "repository", "Repository", "concrete",
            "module/layer/repository"));

        // 'repository' already derives from 'persistence', so the reverse edge is a cycle.
        Assert.Throws<InvalidOperationException>(() => service.Update(
            "module", "layer", "persistence", "Persistence", "abstract",
            "module/layer/repository"));
    }

    [TestMethod]
    public void Update_RejectsDuplicatePlaceholdersAndInvalidBaseUri()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project.Root);

        Assert.Throws<InvalidOperationException>(() => service.Update(
            "module", "layer", "repository", "Repository", "concrete",
            null,
            [
                new DeclaredPlaceholder("db-connection", "Connection", "text"),
                new DeclaredPlaceholder("db-connection", "Duplicate", "text")
            ]));

        Assert.Throws<ArgumentException>(() => service.Update(
            "module", "layer", "repository", "Repository", "concrete",
            "repository"));
    }

    private static ComponentTypeService CreateService(
        string root,
        JsonArchitectureRepository? repository = null) =>
        new(
            repository ?? TestArchitecture.CreateRepository(root),
            new ComponentTypeTemplateStore(root));

    private sealed class ComponentTypeService(
        JsonArchitectureRepository repository,
        IComponentTypeTemplateStore storage)
    {
        private readonly GetComponentType _get = new(repository, storage);
        private readonly UpdateComponentType _update = new(repository, storage);

        public ComponentTypeDetails Get(string moduleId, string layerId, string componentTypeId) =>
            _get.Execute(new GetComponentTypeRequest(moduleId, layerId, componentTypeId));

        public ComponentTypeDetails Update(
            string moduleId,
            string layerId,
            string componentTypeId,
            string name,
            string kind,
            string? baseComponentTypeKey = null,
            IReadOnlyList<DeclaredPlaceholder>? placeholders = null) =>
            _update.Execute(new UpdateComponentTypeRequest(
                moduleId, layerId, componentTypeId, name, kind, baseComponentTypeKey, placeholders));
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

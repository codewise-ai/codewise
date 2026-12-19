using Codewise.Application;
using System.Security.Cryptography;
using System.Text;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ModelMutationTests
{
    [TestMethod]
    public void WriteComponent_CreatesMissingComponentThroughRegistration()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);
        project.Write("specifications/module/layer/repository/template.scriban", "public sealed class {{ componentName }} { }");
        project.Write("src/new-component.cs", "public sealed class NewComponent { }");
        var result = service.WriteComponent(
            "module", "layer", "repository", "new-component", "NewComponent", "boundary", "src/new-component.cs",
            new Dictionary<string, string> { ["db-connection"] = "connection" });

        Assert.IsTrue(result.Created);
        Assert.AreEqual("Component", result.Kind);
        var module = repository.Load().FindModule("module");
        Assert.AreEqual("new-component", module.FindComponent("new-component").Id);
        var persisted = module.FindComponent("new-component");
        Assert.AreEqual("db-connection", persisted.PlaceholderValues.Single().Id);
        Assert.AreEqual(64, persisted.SourceFile!.Sha256!.Length);
        var persistedValuePath = Path.Combine(
            project.Root,
            "specifications",
            "modules", "module", "layers", "layer", "componenttypes", "repository",
            "components", "new-component", "placeholdervalues", "db-connection.json");
        Assert.IsTrue(File.Exists(persistedValuePath));
        StringAssert.Contains(File.ReadAllText(persistedValuePath), "\"value\": \"connection\"");

        var modelSpecifications = new ModelItemSpecificationStore(project.Root);
        var component = new GetArchitectureModel(
                repository,
                TestArchitecture.OpenBoundaryRepository(project.Root))
            .Execute(new ArchitectureReadModelRequest([null]))
            .Modules.SelectMany(module => module.Layers)
            .SelectMany(layer => layer.ComponentTypes)
            .SelectMany(componentType => componentType.Components)
            .Single(item => item.Id == "new-component");
        var placeholderValueKey = component.PlaceholderValues.Single().Key;
        modelSpecifications.Create(placeholderValueKey, "# Placeholder value documentation\n");
        CollectionAssert.AreEqual(new[] { "db-connection" },
            service.GetComponentPlaceholderValues("module", "layer", "repository", "new-component").Keys.ToArray());
        Assert.AreEqual("inSync", service.CheckComponentSourceSync("module", "layer", "repository", "new-component").Status);

        project.Write("src/new-component.cs", "public sealed class Tampered { }");
        Assert.AreEqual("changed", service.CheckComponentSourceSync("module", "layer", "repository", "new-component").Status);
    }

    [TestMethod]
    public void WriteComponent_UpdatesExistingComponentNameBoundaryAndSourcePath()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);
        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "repository")
            .SetFilePathTemplate("src/moved/{{ componentName }}.cs");
        repository.Save(module);
        project.Write("specifications/module/layer/repository/template.scriban", "public sealed class {{ componentName }} { }");
        project.Write("src/UserRepository.cs", "public sealed class UserRepository { }");
        project.Write("src/moved/RenamedRepository.cs", "public sealed class RenamedRepository { }");

        var result = service.WriteComponent(
            "module", "layer", "repository", "user-repository", "RenamedRepository", "internal",
            "src/moved/RenamedRepository.cs", new Dictionary<string, string> { ["db-connection"] = "updated connection" });

        Assert.IsFalse(result.Created);
        var component = repository.Load().FindModule("module").FindComponent("user-repository");
        Assert.AreEqual("RenamedRepository", component.Name);
        Assert.AreEqual("internal", component.BoundaryBindingId);
        Assert.AreEqual("src/moved/RenamedRepository.cs", component.SourceFile!.RelativePath);
        Assert.AreEqual("updated connection\n", service.GetComponentPlaceholderValues(
            "module", "layer", "repository", "user-repository")["db-connection"]);
    }

    [TestMethod]
    public void WriteComponent_RejectsUnknownLayerBoundaryAndMissingSourceFile()
    {
        using var project = new TemporaryProject();
        var (service, _, _) = CreateService(project);
        project.Write("specifications/module/layer/repository/template.scriban", "public sealed class {{ componentName }} { }");
        project.Write("src/user-repository.cs", "public sealed class UserRepository { }");
        var values = new Dictionary<string, string> { ["db-connection"] = "connection" };

        Assert.Throws<KeyNotFoundException>(() => service.WriteComponent(
            "module", "missing", "repository", "user-repository", "UserRepository", "boundary", "src/user-repository.cs", values));
        Assert.Throws<KeyNotFoundException>(() => service.WriteComponent(
            "module", "layer", "repository", "user-repository", "UserRepository", "missing", "src/user-repository.cs", values));
        Assert.Throws<FileNotFoundException>(() => service.WriteComponent(
            "module", "layer", "repository", "user-repository", "UserRepository", "boundary", "src/Missing.cs", values));
    }

    [TestMethod]
    public void WriteComponent_RejectsFilesThatDifferFromRenderedTemplates()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);
        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "repository").SetRequiresTemplate(true);
        repository.Save(module);
        project.Write("specifications/module/layer/repository/template.scriban", "public sealed class {{ componentName }} { }");
        project.Write("src/wrongPath.cs", "public sealed class Candidate { }");
        project.Write("src/candidate.cs", "public sealed class Tampered { }");
        var values = new Dictionary<string, string> { ["db-connection"] = "connection" };

        Assert.Throws<InvalidOperationException>(() => service.WriteComponent(
            "module", "layer", "repository", "candidate", "Candidate", "boundary", "src/wrongPath.cs", values));
        Assert.Throws<InvalidOperationException>(() => service.WriteComponent(
            "module", "layer", "repository", "candidate", "Candidate", "boundary", "src/candidate.cs", values));
    }

    [TestMethod]
    public void WriteComponent_AcceptsFreeFormContentWhenTemplateIsNotRequired()
    {
        using var project = new TemporaryProject();
        var (service, _, _) = CreateService(project);
        project.Write("src/free.cs", "namespace Example;\n\npublic sealed class Free { }\n");

        var result = service.WriteComponent(
            "module", "layer", "repository", "free", "Free", "boundary", "src/free.cs",
            new Dictionary<string, string> { ["db-connection"] = "connection" });

        Assert.IsTrue(result.Created);
        Assert.AreEqual("free", result.Id);
        var persisted = TestArchitecture.OpenRepository(project.Root).Load()
            .FindModule("module").FindComponent("free");
        Assert.AreEqual("src/free.cs", persisted.SourceFile!.RelativePath);
    }

    [TestMethod]
    public void WriteComponent_RejectsInvalidStructuredValuesWithoutWritingPlaceholderFiles()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);
        var storage = new ComponentTypeTemplateStore(project.Root);
        var management = new UpdateComponentType(repository, storage);
        management.Execute(
            new UpdateComponentTypeRequest(
                "module", "layer", "repository", "Repository", "concrete",
                "module/layer/persistence",
                [
                    new DeclaredPlaceholder(
                        "entities", "Entities", "record", Many: true,
                        [
                            new DeclaredField("name", "text"),
                            new DeclaredField("table", "text")
                        ])
                ]));
        project.Write("specifications/module/layer/repository/template.scriban",
            "{{ for e in placeholders[\"entities\"] }}{{ e.name }}{{ end }}");
        project.Write("src/orderRepository.cs", "Order");

        var error = Assert.Throws<InvalidOperationException>(() => service.WriteComponent(
            "module", "layer", "repository", "orderRepository", "OrderRepository", "boundary",
            "src/orderRepository.cs",
            new Dictionary<string, string> { ["entities"] = """[{ "name": "Order" }]""" }));

        StringAssert.Contains(
            error!.Message, "placeholders[\"entities\"][0].table: a value is required.");
        Assert.IsFalse(
            Directory.Exists(Path.Combine(project.Root, "specifications", "module", "layer", "repository", "components")),
            "A rejected value must not create placeholder files.");
    }

    [TestMethod]
    public void WriteCapability_CreatesThenUpdatesInPlace()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);

        var created = service.WriteCapability(
            "module", "repository-access", "repository-fulfillment", "repository-fulfillment",
            [new CapabilityComponent("repository", "user-repository", "layer", "boundary")]);

        Assert.IsTrue(created.Created);
        var module = repository.LoadModule("module");
        var capability = module.FindCapabilityType("repository-access")
            .FindCapability("repository-fulfillment")!;
        var contribution = capability.Components.Single();
        Assert.AreEqual("user-repository", contribution.ComponentId);
        Assert.AreEqual("repository", contribution.SlotId);
        Assert.AreEqual("layer", contribution.LayerId);
        Assert.AreEqual("boundary", contribution.BoundaryId);

        var updated = service.WriteCapability(
            "module", "repository-access", "repository-fulfillment", "Renamed",
            [new CapabilityComponent("repository", "user-repository", "layer", "boundary")]);

        Assert.IsFalse(updated.Created);
        Assert.AreEqual("Renamed", repository.Load().FindModule("module")
            .FindCapabilityType("repository-access").FindCapability("repository-fulfillment")!.Name);
    }

    [TestMethod]
    public void WriteCapability_RejectsUndeclaredSlotAndComponentTypeMismatch()
    {
        using var project = new TemporaryProject();
        var (service, repository, _) = CreateService(project);

        Assert.Throws<KeyNotFoundException>(() => service.WriteCapability(
            "module", "repository-access", "candidate", "Candidate",
            [new CapabilityComponent("missing", "user-repository", "layer", "boundary")]));
        Assert.Throws<KeyNotFoundException>(() => service.WriteCapability(
            "module", "repository-access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "missing-component", "layer", "boundary")]));

        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "persistence")
            .AddComponent(new Component("persistence-component", "persistence-component", "boundary", null));
        repository.Save(module);

        var mismatch = Assert.Throws<InvalidOperationException>(() => service.WriteCapability(
            "module", "repository-access", "candidate", "Candidate",
            [new CapabilityComponent("repository", "persistence-component", "layer", "boundary")]));
        StringAssert.Contains(mismatch!.Message, "requires a component of type 'repository'");
    }

    private static (MutationServices Service, JsonArchitectureRepository Repository, string ModelPath) CreateService(
        TemporaryProject project)
    {
        var modelPath = TestArchitecture.ModelPath(project.Root);
        var repository = TestArchitecture.CreateRepository(project.Root);
        var specificationStorage = new ComponentTypeTemplateStore(project.Root);
        var sourceFiles = new FileSystemProjectSourceFileReader(project.Root);
        var specificationDirectory = Path.Combine(project.Root, "specifications");
        var valueStorage = new PlaceholderValueStore(specificationDirectory);
        var templateRenderer = new DomainComponentTemplateRenderer(
            repository,
            TestArchitecture.CreateBoundaryRepository(project.Root),
            new ComponentTypeTemplateStore(project.Root),
            sourceFiles);
        return (new MutationServices(
                new SetComponent(
                    repository, sourceFiles, templateRenderer, TestPlaceholderValues.Format,
                    valueStorage, new PlaceholderValueBinder()),
                new SetCapability(repository),
                new GetComponentPlaceholderValues(
                    repository, TestPlaceholderValues.Format, valueStorage),
                new CheckComponentSourceSync(repository, sourceFiles)),
            repository, modelPath);
    }

    private sealed class MutationServices(
        SetComponent setComponent,
        SetCapability setCapability,
        GetComponentPlaceholderValues getPlaceholderValues,
        CheckComponentSourceSync checkSourceSync)
    {
        public SetComponentResult WriteComponent(
            string moduleId,
            string layerId,
            string componentTypeId,
            string componentId,
            string name,
            string boundaryId,
            string sourcePath,
            IReadOnlyDictionary<string, string> placeholderValues) =>
            setComponent.Execute(new SetComponentRequest(
                moduleId, layerId, componentTypeId, componentId, name, boundaryId, sourcePath, placeholderValues));

        public IReadOnlyDictionary<string, string> GetComponentPlaceholderValues(
            string moduleId, string layerId, string componentTypeId, string componentId) =>
            getPlaceholderValues.Execute(new GetComponentPlaceholderValuesRequest(
                ComponentKey.Create(moduleId, layerId, componentTypeId, componentId)));

        public ComponentSourceSyncStatus CheckComponentSourceSync(
            string moduleId, string layerId, string componentTypeId, string componentId) =>
            checkSourceSync.Execute(new CheckComponentSourceSyncRequest(
                moduleId, layerId, componentTypeId, componentId));

        public SetCapabilityResult WriteCapability(
            string moduleId,
            string capabilityTypeId,
            string capabilityId,
            string name,
            IReadOnlyList<Codewise.Model.ArchitectureModel.CapabilityComponent> components) =>
            setCapability.Execute(new SetCapabilityRequest(
                moduleId,
                capabilityTypeId,
                capabilityId,
                name,
                components.Select(component => new CapabilityComponentInput(
                    component.SlotId,
                    component.ComponentId,
                    component.LayerId,
                    component.BoundaryId)).ToArray()));
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-mutations-{Guid.NewGuid():N}");

        public TemporaryProject() => Directory.CreateDirectory(Root);

        public void Write(string relativePath, string content)
        {
            var path = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}


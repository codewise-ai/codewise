using System.Globalization;
using Codewise.Application;
using Codewise.Cli.SoftwareArchitecture.Mcp;
using Codewise.Cli.Shared.Mcp;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ComponentWorkflowTests
{
    [TestMethod]
    public void Render_UsesInheritedPathTemplateAndHyphenatedPlaceholder()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("specifications/module/layer/repository/template.scriban",
            "namespace {{ moduleName }};\nclass {{ componentName }} { const string C = \"{{ placeholders[\"db-connection\"] }}\"; }");
        var service = CreateService(project, repository);

        var result = service.RenderComponentTemplate(
            "module", "layer", "repository", "order-repository", "OrderRepository",
            new Dictionary<string, string> { ["db-connection"] = "Server=localhost;Database=orders" });

        Assert.IsTrue(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.AreEqual("src/order-repository.cs", result.RelativePath);
        StringAssert.Contains(result.Content!, "namespace module");
        StringAssert.Contains(result.Content!, "OrderRepository");
        StringAssert.Contains(result.Content!, "Server=localhost;Database=orders");
        Assert.AreEqual(0, result.UnusedPlaceholders.Count);
    }

    [TestMethod]
    public void Render_UsesBoundaryIdInPathTemplate()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var storage = new ComponentTypeTemplateStore(project.Root);
        new CreateComponentType(repository, storage, new ScribanTemplateValidator()).Execute(
            new CreateComponentTypeRequest(
                "module", "layer", "boundary-templated", "BoundaryTemplated", "concrete",
                FilePathTemplate: "UseCases/{{ cw.pascal_case boundaryId }}/{{ cw.pascal_case componentId }}/{{ cw.pascal_case componentId }}.cs",
                ContentTemplate: "class {{ componentName }} { }"));

        var service = CreateService(project, repository);
        var result = service.RenderComponentTemplate(
            "module", "layer", "boundary-templated", "new-thing", "NewThing",
            new Dictionary<string, string>(), boundaryId: "internal");

        Assert.IsTrue(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.AreEqual("UseCases/Internal/NewThing/NewThing.cs", result.RelativePath);
    }

    [TestMethod]
    public void Render_ReportsMissingAndUndeclaredPlaceholderValues()
    {
        using var project = new TemporaryProject();
        var service = CreateService(project, TestArchitecture.CreateRepository(project.Root));

        var result = service.RenderComponentTemplate(
            "module", "layer", "repository", "order-repository", "OrderRepository",
            new Dictionary<string, string> { ["extra-value"] = "unused" });

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors.ToArray(), "Missing placeholder values: db-connection.");
        CollectionAssert.Contains(result.Errors.ToArray(), "Unused values for undeclared placeholders: extra-value.");
    }

    [TestMethod]
    public void Render_RejectsUnknownTemplateVariablesInsteadOfSubstitutingEmptyText()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("specifications/module/layer/repository/template.scriban", "{{ unknownValue }}");
        var service = CreateService(project, repository);

        var result = service.RenderComponentTemplate(
            "module", "layer", "repository", "candidate", "Candidate",
            new Dictionary<string, string> { ["db-connection"] = "connection" });

        Assert.IsFalse(result.IsValid);
        StringAssert.Contains(string.Join(" ", result.Errors), "unknownValue");
    }

    [TestMethod]
    public void ComponentTypeContext_ReturnsTemplateMetadataWithoutSpecification()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("specifications/module/layer/repository/template.scriban",
            "class {{ componentName }} { const string C = \"{{ placeholders[\"db-connection\"] }}\"; }");
        var service = CreateService(project, repository);
        new ModelItemSpecificationStore(project.Root).Create(
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository",
            "# Repository Component Type\n\n## Purpose\n\nRepository type.\n");

        var context = service.GetComponentTypeContext("module", "layer", "repository");

        Assert.AreEqual("src/{{ componentId }}.cs", context.FilePathTemplate);
        Assert.AreEqual("concrete", context.ComponentTypeKind);
        Assert.AreEqual("db-connection", context.Placeholders.Single().Id);
        StringAssert.Contains(context.ContentTemplate!.Content, "placeholders");
        Assert.IsFalse(typeof(ComponentTypeContext).GetProperties().Any(property => property.Name.Contains("Specification", StringComparison.Ordinal)));
        Assert.AreEqual(64, context.ContentTemplate.Sha256.Length);
    }

    [TestMethod]
    public void Preview_InheritsPlaceholdersPathAndContentTemplatesFromBaseType()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "persistence")
            .AddPlaceholder(new ComponentPlaceholder("base-key", "Base value", PlaceholderValueKind.Text, false, []));
        repository.Save(module);
        project.Write("specifications/module/layer/persistence/template.scriban",
            "{{ placeholders['base-key'] }}:{{ placeholders['db-connection'] }}");
        Assert.IsTrue(File.Exists(Path.Combine(project.Root, "specifications", "module", "layer", "persistence", "template.scriban")));
        var service = CreateService(project, repository);

        var context = service.GetComponentTypeContext("module", "layer", "repository");
        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "new-repository", "NewRepository",
            new Dictionary<string, string> { ["base-key"] = "base", ["db-connection"] = "db" });

        CollectionAssert.AreEquivalent(new[] { "base-key", "db-connection" }, context.Placeholders.Select(item => item.Id).ToArray());
        Assert.AreEqual("base:db", preview.Content);
        Assert.AreEqual("src/new-repository.cs", preview.RelativePath);
    }

    [TestMethod]
    public void CreateComponentType_InheritsTemplatesFromItsBaseType()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("specifications/module/layer/persistence/template.scriban", "public class {{ componentName }} { }");
        var storage = new ComponentTypeTemplateStore(project.Root);
        var creator = new CreateComponentType(repository, storage, new ScribanTemplateValidator());

        var created = creator.Execute(new CreateComponentTypeRequest(
            "module", "layer", "worker", "Worker", "concrete",
            BaseComponentTypeKey: "module/layer/persistence"));

        Assert.IsTrue(File.Exists(TestArchitecture.ModelPath(project.Root)));
        Assert.AreEqual("public class {{ componentName }} { }", created.ContentTemplate.Content);
        Assert.IsFalse(File.Exists(Path.Combine(project.Root, "specifications", "module", "layer", "worker", "template.scriban")));
        var componentType = repository.Load().FindModule("module").FindComponentType("layer", "worker");
        Assert.IsNull(componentType.FilePathTemplate);
        Assert.AreEqual(0, componentType.Components.Count);
        Assert.AreEqual(0, componentType.Placeholders.Count);
        Assert.AreEqual("worker", created.ComponentTypeId);
        var templateService = CreateTemplateService(project, repository, storage);
        var templates = templateService.GetComponentTypeContext("module", "layer", "worker");
        Assert.AreEqual("src/{{ componentId }}.cs", templates.FilePathTemplate);
        Assert.AreEqual(created.ContentTemplate.Content, templates.ContentTemplate!.Content);
        var overrideResult = templateService.UpdateComponentTypeTemplate(
            "module", "layer", "worker", "internal class {{ componentName }} { }", templates.ContentTemplate.Sha256);
        Assert.IsTrue(overrideResult.IsValid);
        Assert.IsTrue(File.Exists(Path.Combine(project.Root, "specifications", "module", "layer", "worker", "template.scriban")));
        Assert.AreEqual("public class {{ componentName }} { }",
            storage.ReadComponentTypeTemplate(ComponentTypeKey.Create("module", "layer", "persistence")).Content);
    }

    [TestMethod]
    public void UpdatePathTemplate_ValidatesScribanAndPersistsTheModelAttribute()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var storage = new ComponentTypeTemplateStore(project.Root);
        var service = CreateTemplateService(project, repository, storage);

        var invalid = service.UpdateComponentTypePathTemplate("module", "layer", "repository", "{{ if }} x {{ end }}");
        Assert.IsFalse(invalid.IsValid);
        var updated = service.UpdateComponentTypePathTemplate("module", "layer", "repository", "src/{{ componentName }}.cs");

        Assert.IsTrue(updated.IsValid);
        Assert.AreEqual("src/{{ componentName }}.cs", repository.Load().FindModule("module")
            .FindComponentType("layer", "repository").FilePathTemplate);
        Assert.IsTrue(File.Exists(TestArchitecture.ModelPath(project.Root)));
    }

    [TestMethod]
    public void Render_RejectsTraversalAndExistingSourceFiles()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("specifications/module/layer/repository/template.scriban", "{{ componentName }}");
        var service = CreateService(project, repository);
        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "repository")
            .SetFilePathTemplate("../escape/{{ componentId }}.cs");
        repository.Save(module);

        var traversal = service.RenderComponentTemplate(
            "module", "layer", "repository", "unsafe", "Unsafe",
            new Dictionary<string, string> { ["db-connection"] = "connection" });
        Assert.IsFalse(traversal.IsValid);
        StringAssert.Contains(string.Join(" ", traversal.Errors), "escapes the project directory");

        module = repository.LoadModule("module");
        module.FindComponentType("layer", "repository")
            .SetFilePathTemplate("src/{{ componentId }}.cs");
        repository.Save(module);
        project.Write("src/existing.cs", "already here");
        var overwrite = service.RenderComponentTemplate(
            "module", "layer", "repository", "existing", "Existing",
            new Dictionary<string, string> { ["db-connection"] = "connection" });
        Assert.IsFalse(overwrite.IsValid);
        StringAssert.Contains(string.Join(" ", overwrite.Errors), "already exists");
    }

    [TestMethod]
    public void ModelItemSidecarsUseCanonicalIdentityAndProtectAgainstStaleHashes()
    {
        using var project = new TemporaryProject();
        var storage = new ModelItemSpecificationStore(project.Root);
        const string typeUri = "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository";
        var content = "# Repository Component Type\n\n## Purpose\n\nComponents implement repository behavior.\n";
        var created = storage.Create(typeUri, content);
        Assert.IsTrue(File.Exists(Path.Combine(
            project.Root, "specifications", "modules", "module", "layers", "layer", "componenttypes", "repository.md")));
        var read = new GetSpecification(new ModelItemSpecificationStore(project.Root))
            .Execute(new GetSpecificationRequest(typeUri));
        StringAssert.Contains(read.Value!.Content, "Components implement repository behavior.");
        var readAsset = storage.Read(typeUri);
        Assert.AreEqual(created.Sha256, readAsset.Sha256);
        var updated = storage.Update(typeUri, new SpecificationUpdate(content + "Updated.\n", created.Sha256));
        Assert.AreNotEqual(created.Sha256, updated.Sha256);
        Assert.Throws<SpecificationAssetConflictException>(() =>
            storage.Update(typeUri, new SpecificationUpdate(content, created.Sha256)));

        const string componentUri =
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/user-repository";
        storage.Create(componentUri, "# Purpose\n\nFree-form structured notes.\n");
        Assert.IsNotNull(storage.Read(componentUri));

        const string probeUri =
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/storageProbe";
        var first = storage.Create(probeUri, "# Purpose\nImplement the behavior.\n");
        Assert.Throws<SpecificationAssetAlreadyExistsException>(() => storage.Create(probeUri, "# Purpose\n"));
        Assert.Throws<SpecificationAssetConflictException>(() => storage.Update(probeUri, new SpecificationUpdate("# Purpose\nChanged\n", new string('0', 64))));

        var storedUpdate = storage.Update(probeUri, new SpecificationUpdate("# Purpose\nUpdated behavior.\n", first.Sha256));
        Assert.AreNotEqual(first.Sha256, storedUpdate.Sha256);
        Assert.AreEqual("# Purpose\nUpdated behavior.\n", storage.Read(probeUri).Content);
    }

    [TestMethod]
    public void ComponentTypeAssetReadTools_ReturnEachAssetWithItsHash()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        var specifications = new ModelItemSpecificationStore(project.Root);
        var templateStore = new ComponentTypeTemplateStore(project.Root);
        var sampleStore = new ComponentTypeSampleStore(project.Root);
        var key = ComponentTypeKey.Create("module", "layer", "order-repository");
        new CreateComponentType(repository, templateStore, new ScribanTemplateValidator()).Execute(
            new CreateComponentTypeRequest(
                "module", "layer", "order-repository", "OrderRepository", "concrete",
                FilePathTemplate: "src/{{ componentId }}.cs",
                ContentTemplate: "class {{ componentName }} { }",
                Placeholders: [new DeclaredPlaceholder("db-connection", "Db connection")]));
        var setSpecification = new SetSpecification(specifications);
        _ = setSpecification.Execute(new SetSpecificationRequest(
            key.ToStorageKey(), new SpecificationUpdate("# Repository\n", null)));
        _ = setSpecification.Execute(new SetSpecificationRequest(
            PlaceholderKey.Create(key, "db-connection").ToStorageKey(),
            new SpecificationUpdate("# Db connection\n", null)));
        _ = new SetComponentTypeSample(repository, sampleStore).Execute(
            new SetComponentTypeSampleRequest(
                key, new SpecificationUpdate("# Order repository sample\n", null)));

        var contentTemplate = ComponentTemplateTools.ReadComponentTypeContentTemplate(
            "module", "layer", "order-repository",
            new GetComponentTypeContentTemplate(repository, templateStore));
        Assert.AreEqual("class {{ componentName }} { }", contentTemplate.Content);
        Assert.IsFalse(string.IsNullOrWhiteSpace(contentTemplate.Sha256));

        var pathTemplate = ComponentTemplateTools.ReadComponentTypePathTemplate(
            "module", "layer", "order-repository",
            new GetComponentTypePathTemplate(repository, new Sha256ContentHash()));
        Assert.AreEqual("src/{{ componentId }}.cs", pathTemplate.Content);
        Assert.IsFalse(string.IsNullOrWhiteSpace(pathTemplate.Sha256));

        var sample = ComponentTemplateTools.ReadComponentTypeSample(
            "module", "layer", "order-repository",
            new GetComponentTypeSample(repository, sampleStore));
        Assert.AreEqual("# Order repository sample\n", sample.Content);
        Assert.IsFalse(string.IsNullOrWhiteSpace(sample.Sha256));

        var context = ComponentTemplateTools.ReadComponentTypeContext(
            "module", "layer", "order-repository",
            new GetComponentTypeContext(repository, templateStore));
        Assert.AreEqual("class {{ componentName }} { }", context.ContentTemplate?.Content);

        var specification = new GetSpecification(specifications)
            .Execute(new GetSpecificationRequest(key.ToStorageKey()));
        Assert.AreEqual("# Repository\n", specification.Value?.Content);
        var placeholderSpecification = new GetSpecification(specifications)
            .Execute(new GetSpecificationRequest(PlaceholderKey.Create(key, "db-connection").ToStorageKey()));
        Assert.AreEqual("# Db connection\n", placeholderSpecification.Value?.Content);
    }

    [TestMethod]
    public void ComponentSidecarLookup_UsesTheModelItemIdentity()
    {
        using var project = new TemporaryProject();
        const string componentPath =
            "modules/module/layers/layer/componenttypes/repository/components/user-repository.md";
        project.Write($"specifications/{componentPath}", "# Purpose\nRepository details.\n");
        var specifications = new ModelItemSpecificationStore(project.Root);
        const string componentUri =
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/user-repository";

        Assert.IsTrue(specifications.Exists(componentUri));
        File.Delete(Path.Combine(project.Root, "specifications", componentPath.Replace('/', Path.DirectorySeparatorChar)));
        Assert.IsFalse(specifications.Exists(componentUri));
        Assert.IsFalse(specifications.Exists(
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/missingComponent"));
    }

    [TestMethod]
    public void ComponentSpecificationWriteAcceptsFreeFormMarkdownForExistingItem()
    {
        using var project = new TemporaryProject();
        var itemSpecifications = new ModelItemSpecificationStore(project.Root);
        var result = itemSpecifications.Create(
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/user-repository",
            "# Purpose\nFree-form notes.\n");

        StringAssert.Contains(result.Content, "Free-form notes.");
    }

    [TestMethod]
    public void RegisterComponent_RequiresExistingProjectSourceAndPersistsTheModel()
    {
        using var project = new TemporaryProject();
        var repository = TestArchitecture.CreateRepository(project.Root);
        project.Write("src/new-component.cs", "public sealed class NewComponent { }");
        var registration = new RegisterComponent(
            repository,
            new FileSystemProjectSourceFileReader(project.Root));

        var result = registration.Execute(new RegisterComponentRequest(
            "module", "layer", "repository", "new-component", "NewComponent", "boundary", "src/new-component.cs"));

        Assert.AreEqual("new-component", result.ComponentId);
        Assert.AreEqual("src/new-component.cs", result.SourcePath);
        Assert.IsTrue(File.Exists(TestArchitecture.ModelPath(project.Root)));
        Assert.IsTrue(repository.Load().FindModule("module").FindComponentType("layer", "repository")
            .Components.Any(component => component.Id == "new-component"));
        Assert.IsTrue(TestArchitecture.OpenRepository(project.Root).Load()
            .FindModule("module").FindComponentType("layer", "repository")
            .Components.Any(component => component.Id == "new-component"));
    }

    [TestMethod]
    public void Render_GeneratesCodeFromAStructuredPlaceholder()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "{{ for e in placeholders[\"entities\"] }}{{ e.name }}:{{ e.table }}"
            + "{{ if e.cached }}:cached{{ end }};{{ end }}");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string> { ["db-connection"] = "db", ["entities"] = EntitiesJson });

        Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
        Assert.AreEqual("Order:orders:cached;Invoice:invoices;", preview.Content);

        var context = service.GetComponentTypeContext("module", "layer", "repository");
        var entities = context.Placeholders.Single(placeholder => placeholder.Id == "entities");
        Assert.AreEqual("record", entities.ValueType);
        Assert.IsTrue(entities.Many);
        Assert.AreEqual("cached", entities.Fields![3].Id);
    }

    [TestMethod]
    public void Render_ProducesTheSameContentRegardlessOfYamlKeyOrder()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "{{ for e in placeholders[\"entities\"] }}{{ e.name }}|{{ e.table }};{{ end }}");
        var service = CreateTemplateService(project, repository, storage);

        var first = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string>
            {
                ["db-connection"] = "db",
                ["entities"] = """[{ "name": "Order", "table": "orders" }]"""
            });
        var second = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string>
            {
                ["db-connection"] = "db",
                ["entities"] = """[{ "table": "orders", "name": "Order" }]"""
            });

        Assert.IsTrue(first.IsValid, string.Join(" | ", first.Errors));
        Assert.AreEqual(first.Content, second.Content);
    }

    [TestMethod]
    public void Render_FormatsNumbersWithTheInvariantCulture()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "{{ for e in placeholders[\"entities\"] }}{{ e.count }};{{ end }}");
        var service = CreateTemplateService(project, repository, storage);

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var preview = service.RenderComponentTemplate(
                "module", "layer", "repository", "orders", "Orders",
                new Dictionary<string, string>
                {
                    ["db-connection"] = "db",
                    ["entities"] = """[{ "name": "Order", "count": 1.5 }]"""
                });

            Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
            Assert.AreEqual("1.5;", preview.Content);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [TestMethod]
    public void Render_FollowsTheTemplateLineEndingConvention()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "line1\r\n{{ placeholders[\"db-connection\"] }}\r\n");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string>
            {
                ["db-connection"] = "|-\n  a\n  b",
                ["entities"] = "[]"
            });

        Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
        Assert.AreEqual("line1\r\na\r\nb\r\n", preview.Content);
    }

    [TestMethod]
    public void Render_EscapesInterpolatedValuesForTheTargetSyntax()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "const string C = \"{{ cw.stringLiteral placeholders[\"db-connection\"] }}\";\n"
            + "var raw = {{ cw.json placeholders[\"db-connection\"] }};\n"
            + "var member = {{ cw.identifier \"order-item\" }};");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string>
            {
                ["db-connection"] = "\"a\\\"b\\nc\"",
                ["entities"] = EntitiesJson
            });

        Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
        StringAssert.Contains(preview.Content, "a\\\"b\\nc");
        StringAssert.Contains(preview.Content, "var raw = \"a\\\"b\\nc\";");
        StringAssert.Contains(preview.Content, "var member = order_item;");
        Assert.IsFalse(preview.Content!.Contains("a\"b\nc"), "The newline must be escaped, not embedded.");
    }

    [TestMethod]
    public void Render_ConvertsComponentIdsToTargetCaseConventions()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "pascal={{ cw.pascal_case \"order-item\" }}\n"
            + "camel={{ cw.camel_case \"order-item\" }}\n"
            + "snake={{ cw.snake_case \"order-item\" }}\n"
            + "kebab={{ cw.kebab_case \"OrderItem\" }}\n"
            + "remove={{ cw.remove_suffix \"layer-kind\" \"-kind\" }}");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "order-item", "Order item",
            new Dictionary<string, string>
            {
                ["db-connection"] = "connection",
                ["entities"] = "[]"
            });

        Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
        StringAssert.Contains(preview.Content, "pascal=OrderItem");
        StringAssert.Contains(preview.Content, "camel=orderItem");
        StringAssert.Contains(preview.Content, "snake=order_item");
        StringAssert.Contains(preview.Content, "kebab=order-item");
        StringAssert.Contains(preview.Content, "remove=layer");
    }

    [TestMethod]
    public void Render_ConvertsKebabCaseComponentIdsInPathTemplates()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        SetPathTemplate(repository, "Codewise.Model/Entities/{{ cw.pascal_case componentId }}.cs");
        project.Write("specifications/module/layer/repository/template.scriban",
            "public sealed class {{ cw.pascal_case componentId }} {}");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "domain-entity", "Domain entity",
            new Dictionary<string, string>
            {
                ["db-connection"] = "connection",
                ["entities"] = "[]"
            });

        Assert.IsTrue(preview.IsValid, string.Join(" | ", preview.Errors));
        Assert.AreEqual("Codewise.Model/Entities/DomainEntity.cs", preview.RelativePath);
        StringAssert.Contains(preview.Content, "public sealed class DomainEntity");

        SetPathTemplate(
            repository,
            "Codewise.Model/Entities/{{ cw.pascal_case (cw.remove_suffix componentId \"-kind\") }}Kind.cs");
        var enumPreview = service.RenderComponentTemplate(
            "module", "layer", "repository", "layer-kind", "Layer kind",
            new Dictionary<string, string>
            {
                ["db-connection"] = "connection",
                ["entities"] = "[]"
            });

        Assert.IsTrue(enumPreview.IsValid, string.Join(" | ", enumPreview.Errors));
        Assert.AreEqual("Codewise.Model/Entities/LayerKind.cs", enumPreview.RelativePath);
    }

    [TestMethod]
    public void Render_ReportsTheExpectedShapeWhenAStructuredValueIsInvalid()
    {
        using var project = new TemporaryProject();
        var (repository, storage) = CreateProjectRepository(project);
        DeclareStructuredPlaceholders(repository, storage);
        project.Write("specifications/module/layer/repository/template.scriban",
            "{{ for e in placeholders[\"entities\"] }}{{ e.name }}{{ end }}");
        var service = CreateTemplateService(project, repository, storage);

        var preview = service.RenderComponentTemplate(
            "module", "layer", "repository", "orders", "Orders",
            new Dictionary<string, string>
            {
                ["db-connection"] = "db",
                ["entities"] = """[{ "table": "orders" }]"""
            });

        Assert.IsFalse(preview.IsValid);
        var errors = string.Join(" | ", preview.Errors);
        StringAssert.Contains(errors, "placeholders[\"entities\"][0].name: a value is required.");
        StringAssert.Contains(errors, "expected a YAML sequence of objects with fields");
    }

    private const string EntitiesJson = """
        [
          { "name": "Order", "table": "orders", "cached": true },
          { "name": "Invoice", "table": "invoices" }
        ]
        """;

    private static (JsonArchitectureRepository Repository, ComponentTypeTemplateStore Storage) CreateProjectRepository(
        TemporaryProject project) =>
        (TestArchitecture.CreateRepository(project.Root), new ComponentTypeTemplateStore(project.Root));

    private static void SetPathTemplate(JsonArchitectureRepository repository, string template)
    {
        var module = repository.LoadModule("module");
        module.FindComponentType("layer", "repository").SetFilePathTemplate(template);
        repository.Save(module);
    }

    private static void DeclareStructuredPlaceholders(
        IArchitectureRepository repository,
        IComponentTypeTemplateStore storage)
    {
        var management = new UpdateComponentType(repository, storage);
        management.Execute(new UpdateComponentTypeRequest(
            "module", "layer", "repository", "Repository", "concrete",
            "module/layer/persistence",
            [
                new DeclaredPlaceholder("db-connection", "Connection string", "text"),
                new DeclaredPlaceholder(
                    "entities", "Entities", "record", Many: true,
                    [
                        new DeclaredField("name", "text"),
                        new DeclaredField("table", "text", Required: false),
                        new DeclaredField("count", "number", Required: false),
                        new DeclaredField("cached", "boolean", Required: false)
                    ])
            ]));
    }

    private static TemplateAssetService CreateService(
        TemporaryProject project,
        JsonArchitectureRepository repository) =>
        CreateTemplateService(project, repository, new ComponentTypeTemplateStore(project.Root));

    private static TemplateAssetService CreateTemplateService(
        TemporaryProject project,
        JsonArchitectureRepository repository,
        IComponentTypeTemplateStore storage)
    {
        var renderer = new DomainComponentTemplateRenderer(
            repository,
            TestArchitecture.CreateBoundaryRepository(project.Root),
            new ComponentTypeTemplateStore(project.Root),
            new FileSystemProjectSourceFileReader(project.Root));
        return new TemplateAssetService(
            repository,
            repository,
            storage,
            renderer,
            new ScribanTemplateValidator(),
            new Sha256ContentHash());
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-tests-{Guid.NewGuid():N}");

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


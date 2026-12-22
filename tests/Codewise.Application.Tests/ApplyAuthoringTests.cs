using Codewise.Cli;
using Codewise.Cli.Shared.Authoring;
using Codewise.Cli.Shared.Mcp;
using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ApplyAuthoringTests
{
    [TestMethod]
    public void ApplyArchitecture_CreatesLayersTypesTemplatesAndSlots()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();

        var result = service.Execute(ArchitectureDocument());

        Assert.IsTrue(result.Ok, Messages(result));
        Assert.IsFalse(result.DryRun);
        var architecture = workspace.Architectures.LoadArchitecture("catalog");
        Assert.AreEqual(2, architecture.Layers.Count);
        Assert.IsTrue(architecture.FindLayer("app").Dependencies.Contains("domain"));
        var entity = architecture.FindComponentType("domain", "entity");
        Assert.IsTrue(entity.RequiresTemplate);
        var serviceType = architecture.FindComponentType("app", "service");
        Assert.AreEqual(
            "catalog/domain/entity",
            serviceType.BaseComponentType!.ToString());
        var slot = architecture.FindCapabilityType("services").FindSlot("entity-slot");
        Assert.AreEqual("catalog/domain/entity", slot.ComponentTypeId);
        Assert.IsTrue(workspace.Templates.ComponentTypeTemplateExists(
            ComponentTypeKey.Create("catalog", "domain", "entity")));
    }

    [TestMethod]
    public void ApplyArchitecture_IsIdempotent()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();

        Assert.IsTrue(service.Execute(ArchitectureDocument()).Ok);
        var second = service.Execute(ArchitectureDocument());

        Assert.IsTrue(second.Ok, Messages(second));
        var architecture = workspace.Architectures.LoadArchitecture("catalog");
        Assert.AreEqual(2, architecture.Layers.Count);
        Assert.AreEqual(1, architecture.FindCapabilityType("services").Slots.Count);
    }

    [TestMethod]
    public void ApplyArchitecture_DryRunDoesNotPersist()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();

        var result = service.Execute(ArchitectureDocument() with { DryRun = true });

        Assert.IsTrue(result.Ok, Messages(result));
        Assert.IsTrue(result.DryRun);
        Assert.IsFalse(workspace.Architectures.Exists("catalog"));
        Assert.IsTrue(result.Actions.Any(item => item.Action == "created"));
    }

    [TestMethod]
    public void ApplyArchitecture_ReportsUnknownReferences()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();

        var document = ArchitectureDocument() with
        {
            ComponentTypes =
            [
                new ApplyComponentType(
                    "domain", "entity", "Entity", "concrete",
                    BaseComponentTypeKey: "catalog/domain/missing")
            ]
        };

        var result = service.Execute(document);

        Assert.IsFalse(result.Ok);
        StringAssert.Contains(result.Errors.Single().Path, "baseComponentTypeKey");
    }

    [TestMethod]
    public void ApplyArchitecture_RequiresContentWhenTheTypeRequiresATemplate()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();

        var document = ArchitectureDocument() with
        {
            ComponentTypes =
            [
                new ApplyComponentType("domain", "entity", "Entity", "concrete", RequiresTemplate: true)
            ],
            CapabilityTypes = null
        };

        var result = service.Execute(document);

        Assert.IsFalse(result.Ok);
        StringAssert.Contains(result.Errors.Single().Path, "contentTemplate");
    }

    [TestMethod]
    public void ApplySystemDesign_CreatesBoundaryModuleComponentAndCapability()
    {
        using var workspace = new Workspace();
        workspace.Write("src/order.cs", "public sealed class Order { }");
        var architecture = workspace.Provider.GetRequiredService<ApplyArchitectureService>();
        var system = workspace.Provider.GetRequiredService<ApplySystemDesignService>();
        Assert.IsTrue(architecture.Execute(ArchitectureDocument()).Ok);

        var result = system.Execute(SystemDesignDocument());

        Assert.IsTrue(result.Ok, Messages(result));
        var module = workspace.Modules.LoadModule("orders");
        Assert.AreEqual("catalog", module.ArchitectureId);
        Assert.AreEqual("order", module.FindComponent("order").Id);
        var order = module.FindComponent("order");
        Assert.AreEqual("ordering", order.BoundaryBindingId);
        Assert.AreEqual("ordering", module.ResolveBoundaryId(order.BoundaryBindingId));
        var capability = module.FindCapabilityType("services").FindCapability("order-service");
        Assert.IsNotNull(capability);
        var component = capability!.Components.Single();
        Assert.AreEqual("entity-slot", component.SlotId);
        Assert.AreEqual("order", component.ComponentId);
        Assert.AreEqual("domain", component.LayerId);
        Assert.AreEqual("ordering", component.BoundaryId);
    }

    [TestMethod]
    public void ApplySystemDesign_SetsAndUpdatesTheModuleRootPath()
    {
        using var workspace = new Workspace();
        var architecture = workspace.Provider.GetRequiredService<ApplyArchitectureService>();
        var system = workspace.Provider.GetRequiredService<ApplySystemDesignService>();
        Assert.IsTrue(architecture.Execute(ArchitectureDocument()).Ok);

        var created = system.Execute(new ApplySystemDesignRequest(
            Modules: [new ApplyModule("orders", "Orders", "catalog", RootPath: "apps/orders")]));
        Assert.IsTrue(created.Ok, Messages(created));
        Assert.AreEqual("apps/orders", workspace.Modules.LoadModule("orders").RootPath.Value);

        var updated = system.Execute(new ApplySystemDesignRequest(
            Modules: [new ApplyModule("orders", "Orders", "catalog", RootPath: "./apps//store/")]));
        Assert.IsTrue(updated.Ok, Messages(updated));
        Assert.AreEqual("apps/store", workspace.Modules.LoadModule("orders").RootPath.Value);

        var invalid = system.Execute(new ApplySystemDesignRequest(
            Modules: [new ApplyModule("orders", "Orders", "catalog", RootPath: "../outside")]));
        Assert.IsFalse(invalid.Ok);
        StringAssert.Contains(invalid.Errors.Single().Path, "modules[orders].rootPath");
    }

    [TestMethod]
    public void ApplySystemDesign_DryRunDoesNotPersist()
    {
        using var workspace = new Workspace();
        workspace.Write("src/order.cs", "public sealed class Order { }");
        var architecture = workspace.Provider.GetRequiredService<ApplyArchitectureService>();
        var system = workspace.Provider.GetRequiredService<ApplySystemDesignService>();
        Assert.IsTrue(architecture.Execute(ArchitectureDocument()).Ok);

        var result = system.Execute(SystemDesignDocument() with { DryRun = true });

        Assert.IsTrue(result.Ok, Messages(result));
        Assert.IsFalse(workspace.Boundaries.Read().Boundaries.Any(item => item.Id == "ordering"));
        Assert.IsFalse(workspace.Modules.Read().Any(item => item.Id == "orders"));
    }

    [TestMethod]
    public void ApplySystemDesign_RejectsAMissingSourceFile()
    {
        using var workspace = new Workspace();
        var system = workspace.Provider.GetRequiredService<ApplySystemDesignService>();

        var result = system.Execute(SystemDesignDocument());

        Assert.IsFalse(result.Ok);
        StringAssert.Contains(result.Errors.Single().Path, "sourcePath");
    }

    [TestMethod]
    public async Task QueryModel_ResolvesSlotComponentTypesFromArchitectureDefinitionsWithoutModules()
    {
        using var workspace = new Workspace();
        var service = workspace.Provider.GetRequiredService<ApplyArchitectureService>();
        Assert.IsTrue(service.Execute(ArchitectureDocument()).Ok);
        var query = workspace.Provider.GetRequiredService<QueryArchitectureModel>();

        var json = await query.Execute(new QueryArchitectureModelRequest(
            "{ architectures { capabilityTypes { slots { id componentType { id key } } } } }"));

        var root = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.IsNull(root["errors"]);
        var slot = root["data"]!["architectures"]!.AsArray()[0]!["capabilityTypes"]!.AsArray()[0]!
            ["slots"]!.AsArray()[0]!;
        Assert.AreEqual("entity-slot", slot["id"]!.GetValue<string>());
        Assert.IsNotNull(slot["componentType"]);
        Assert.AreEqual("entity", slot["componentType"]!["id"]!.GetValue<string>());
    }

    [TestMethod]
    public void WriteSpecification_CreatesUpdatesAndRejectsStaleHashes()
    {
        using var workspace = new Workspace();
        var handler = workspace.Provider.GetRequiredService<SetSpecification>();
        var reader = workspace.Provider.GetRequiredService<GetSpecification>();
        const string key = "@MODULES/catalog/@LAYERS/domain/@COMPONENTTYPES/entity";

        var first = SpecificationWriteTools.WriteSpecification(key, "# Entity\n", handler);

        Assert.AreEqual(64, first.Length);
        var read = reader.Execute(new GetSpecificationRequest(key));
        Assert.IsTrue(read.IsSuccess);
        Assert.AreEqual("# Entity\n", read.Value!.Content);

        var second = SpecificationWriteTools.WriteSpecification(
            key, "# Entity updated\n", handler, first);
        Assert.AreNotEqual(first, second);

        var stale = Assert.Throws<InvalidOperationException>(() =>
            SpecificationWriteTools.WriteSpecification(key, "# Stale\n", handler, first));
        StringAssert.Contains(stale.Message, "conflict");
    }

    private static ApplyArchitectureRequest ArchitectureDocument() =>
        new(
            "catalog",
            "Catalog",
            Layers:
            [
                new ApplyLayer("domain", "Domain", "regular", []),
                new ApplyLayer("app", "App", "regular", ["domain"])
            ],
            ComponentTypes:
            [
                new ApplyComponentType(
                    "domain", "entity", "Entity", "concrete",
                    "src/{{ componentId }}.cs",
                    "public sealed class {{ componentName }} { }",
                    RequiresTemplate: true),
                new ApplyComponentType(
                    "app", "service", "Service", "concrete",
                    BaseComponentTypeKey: "catalog/domain/entity")
            ],
            CapabilityTypes:
            [
                new ApplyCapabilityType(
                    "services", "Services",
                    [new ApplyCapabilitySlot("entity-slot", false, "catalog/domain/entity")])
            ]);

    private static ApplySystemDesignRequest SystemDesignDocument() =>
        new(
            Boundaries: [new ApplyBoundary("ordering", "Ordering")],
            Modules: [new ApplyModule("orders", "Orders", "catalog")],
            Components:
            [
                new ApplyComponent(
                    "orders", "domain", "entity", "order", "Order",
                    "ordering", "src/order.cs")
            ],
            Capabilities:
            [
                new ApplyCapability(
                    "orders", "services", "order-service", "OrderService",
                    [
                        new ApplyCapabilityComponent(
                            "entity-slot", "order", "domain", "ordering")
                    ])
            ]);

    private static string Messages(ApplyResult result) =>
        string.Join(" | ", result.Errors.Select(error => $"{error.Path}: {error.Message}"));

    private sealed class Workspace : IDisposable
    {
        public Workspace()
        {
            Directory.CreateDirectory(Root);
            var services = new ServiceCollection();
            services.AddCodewise(new CodewiseServiceOptions(
                Root,
                Path.Combine(Root, "specifications"),
                Root,
                new JsonArchitectureStore().OpenOrCreate(Root),
                new JsonBoundaryCatalogStore().OpenOrCreate(Root)));
            Provider = services.BuildServiceProvider();
        }

        public string Root { get; } =
            Path.Combine(Path.GetTempPath(), $"codewise-authoring-{Guid.NewGuid():N}");

        public ServiceProvider Provider { get; }

        public IArchitectureRepository Architectures =>
            Provider.GetRequiredService<IArchitectureRepository>();

        public IModuleRepository Modules =>
            Provider.GetRequiredService<IModuleRepository>();

        public IBoundaryCatalogRepository Boundaries =>
            Provider.GetRequiredService<IBoundaryCatalogRepository>();

        public IComponentTypeTemplateStore Templates =>
            Provider.GetRequiredService<IComponentTypeTemplateStore>();

        public void Write(string relativePath, string content)
        {
            var path = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        public void Dispose()
        {
            Provider.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}

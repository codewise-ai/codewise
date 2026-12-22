using System.Text.Json;
using System.Text.Json.Nodes;
using Codewise.Cli.ReadModel.Contracts;
using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class ModelGraphQlQueryTests
{
    [TestMethod]
    public void GetArchitectureReadModel_ReturnsTypedModulesFilteredById()
    {
        var repository = TestArchitecture.CreateMemoryRepository();

        var readModel = new GetArchitectureModel(
                repository,
                TestArchitecture.CreateMemoryBoundaryRepository())
            .Execute(new ArchitectureReadModelRequest(["billing"]));

        Assert.AreEqual(1, readModel.Modules.Count);
        Assert.AreEqual("billing", readModel.Modules[0].Id);
        Assert.AreEqual("@MODULES/billing", readModel.Modules[0].Key);
        Assert.IsTrue(readModel.Modules[0].Layers.Count > 0);
    }

    [TestMethod]
    public void GetArchitectureReadModel_PreservesCyclicLayerDependenciesWithoutRecursingForever()
    {
        var repository = TestArchitecture.CreateMemoryRepository();
        var module = repository.Read().FindModule("module");
        module.FindLayer("layer").AddDependency("application");
        module.FindLayer("application").AddDependency("layer");

        var readModel = new GetArchitectureModel(
                repository,
                TestArchitecture.CreateMemoryBoundaryRepository())
            .Execute(new ArchitectureReadModelRequest(["module"]));

        var layer = readModel.Modules[0].Layers.Single(item => item.Id == "layer");
        var application = layer.Dependencies.Single(item => item.Id == "application");
        var circularDependencies = application.Dependencies.Where(item => item.Id == "layer").ToArray();
        Assert.AreEqual(2, circularDependencies.Length);
        Assert.IsTrue(circularDependencies.All(item => ReferenceEquals(layer, item)));
    }

    [TestMethod]
    public async Task Execute_NavigatesContainmentReferencesAsLists()
    {
        var data = await Execute("{ modules { id name rootPath layers { id componentTypes { id kind } } } }");

        var modules = data["modules"]!.AsArray();
        Assert.AreEqual(2, modules.Count);
        Assert.AreEqual("module", modules[0]!["id"]!.GetValue<string>());
        Assert.AreEqual(".", modules[0]!["rootPath"]!.GetValue<string>());
        Assert.AreEqual("billing", modules[1]!["id"]!.GetValue<string>());

        var layers = modules[0]!["layers"]!.AsArray();
        Assert.AreEqual(3, layers.Count, "A single-valued collection reference must be exposed as a list.");
        Assert.AreEqual("layer", layers[0]!["id"]!.GetValue<string>());

        var componentTypes = layers[0]!["componentTypes"]!.AsArray();
        CollectionAssert.AreEqual(
            new[] { "abstract", "concrete" },
            componentTypes.Select(item => item!["kind"]!.GetValue<string>()).ToArray());
    }

    [TestMethod]
    public async Task Execute_ResolvesCrossReferencesToSingularObjects()
    {
        var data = await Execute(
            "{ modules(id: \"module\") { id capabilityTypes { capabilities { id components { slotId componentId layerId boundaryId component { id sourceFile { path } boundary { id } } slot { id } layer { id } } } } } }");

        var capability = data["modules"]!.AsArray()[0]!["capabilityTypes"]!.AsArray()[0]!
            ["capabilities"]!.AsArray()[0]!;
        Assert.AreEqual("user-repository-access", capability["id"]!.GetValue<string>());
        var contribution = capability["components"]!.AsArray()[0]!;
        Assert.AreEqual("repository", contribution["slotId"]!.GetValue<string>());
        Assert.AreEqual("user-repository", contribution["componentId"]!.GetValue<string>());
        Assert.AreEqual("layer", contribution["layerId"]!.GetValue<string>());
        Assert.AreEqual("boundary", contribution["boundaryId"]!.GetValue<string>());
        var component = contribution["component"]!;
        Assert.AreEqual("user-repository", component["id"]!.GetValue<string>());
        Assert.AreEqual("src/UserRepository.cs", component["sourceFile"]!["path"]!.GetValue<string>());
        Assert.AreEqual("boundary", component["boundary"]!["id"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task Execute_FiltersListItemsByIdArguments()
    {
        var data = await Execute("{ modules(id: \"billing\") { id layers(id: \"billing-layer\") { id } } }");

        var modules = data["modules"]!.AsArray();
        Assert.AreEqual(1, modules.Count);
        Assert.AreEqual("billing", modules[0]!["id"]!.GetValue<string>());
        Assert.AreEqual("billing-layer", modules[0]!["layers"]!.AsArray()[0]!["id"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task Execute_SupportsAliasesAndTypename()
    {
        var data = await Execute("{ modules { kind: __typename identifier: id name } }");

        var module = data["modules"]!.AsArray()[0]!;
        Assert.AreEqual("Module", module["kind"]!.GetValue<string>());
        Assert.AreEqual("module", module["identifier"]!.GetValue<string>());
        Assert.IsNull(module["id"], "An alias must replace the original response name.");
    }

    [TestMethod]
    public async Task Execute_ModelQueryExecutorAllowsSchemaIntrospection()
    {
        var services = new ServiceCollection();
        services.AddSingleton<GetArchitectureModel>(
            new GetArchitectureModel(
                TestArchitecture.CreateMemoryRepository(),
                TestArchitecture.CreateMemoryBoundaryRepository()));
        services.AddGraphQLServer().AddArchitectureModelQuery();
        await using var provider = services.BuildServiceProvider();
        var executor = new GraphQlModelQueryExecutor(
            provider.GetRequiredService<IRequestExecutorProvider>());

        var json = await executor.ExecuteAsync(
            "{ __type(name: \"ComponentType\") { fields { name } } }");

        var envelope = JsonNode.Parse(json)!.AsObject();
        Assert.IsNull(envelope["errors"]);
        var fields = envelope["data"]!["__type"]!["fields"]!.AsArray()
            .Select(field => field!["name"]!.GetValue<string>())
            .ToArray();
        CollectionAssert.Contains(fields, "requiresTemplate");
        CollectionAssert.Contains(fields, "cardinality");
        CollectionAssert.Contains(fields, "placeholders");
    }

    [TestMethod]
    public async Task Execute_DoesNotExposeStoragePaths()
    {
        StringAssert.Contains(
            (await ExecuteErrors("{ modules { id specificationPath } }"))[0],
            "specificationPath");
        StringAssert.Contains(
            (await ExecuteErrors("{ modules { path } }"))[0],
            "path");
    }

    [TestMethod]
    public async Task Execute_ExposesLayerKindAndDependencies()
    {
        var data = await Execute("{ modules(id: \"module\") { layers { id kind dependencies { id kind } } } }");

        var layers = data["modules"]!.AsArray()[0]!["layers"]!.AsArray();
        CollectionAssert.AreEqual(
            new[] { "regular", "regular", "regular" },
            layers.Select(item => item!["kind"]!.GetValue<string>()).ToArray());
        var application = layers.Single(item => item!["id"]!.GetValue<string>() == "application")!;
        CollectionAssert.AreEquivalent(
            new[] { "regular", "regular" },
            application["dependencies"]!.AsArray()
                .Select(item => item!["kind"]!.GetValue<string>())
                .ToArray());
    }

    [TestMethod]
    public async Task Execute_ExposesStructuredPlaceholderFields()
    {
        var repository = TestArchitecture.CreateMemoryRepository();
        repository.Read()
            .FindModule("module")
            .FindLayer("layer")
            .FindComponentType("repository")
            .ReplacePlaceholders(
            [
                new ComponentPlaceholder("settings", "Settings", 
                    PlaceholderValueKind.Record,
                    false,
                    [
                        new PlaceholderField("host", "Host", PlaceholderValueKind.Text, true, false, []),
                        new PlaceholderField("size", null, PlaceholderValueKind.Number, true, false, [])
                    ])
            ]);

        var data = await Execute(repository, """
            {
              modules(id: "module") {
                layers(id: "layer") {
                  componentTypes(id: "repository") {
                    placeholders(id: "settings") {
                      id valueType many
                      fields { id name valueType required many
                        fields { id name valueType required many } }
                    }
                  }
                }
              }
            }
            """);

        var placeholder = data["modules"]!.AsArray()[0]!["layers"]!.AsArray()[0]!
            ["componentTypes"]!.AsArray()[0]!["placeholders"]!.AsArray()[0]!;
        Assert.AreEqual("record", placeholder["valueType"]!.GetValue<string>());
        Assert.IsFalse(placeholder["many"]!.GetValue<bool>());

        var fields = placeholder["fields"]!.AsArray();
        Assert.AreEqual("host", fields[0]!["id"]!.GetValue<string>());
        Assert.AreEqual("Host", fields[0]!["name"]!.GetValue<string>());
        Assert.AreEqual("text", fields[0]!["valueType"]!.GetValue<string>());
        Assert.IsTrue(fields[0]!["required"]!.GetValue<bool>());

        Assert.AreEqual("size", fields[1]!["id"]!.GetValue<string>());
        Assert.AreEqual("number", fields[1]!["valueType"]!.GetValue<string>());
        Assert.IsTrue(fields[1]!["required"]!.GetValue<bool>());
    }

    [TestMethod]
    public async Task Execute_ExposesReservedBoundariesAndContractualDependencies()
    {
        var data = await Execute("{ boundaries { id dependencies { id } } }");

        var boundaries = data["boundaries"]!.AsArray();
        CollectionAssert.AreEquivalent(
            new[] { "boundary", "internal", "external", "billing-boundary", "shared", "composition" },
            boundaries.Select(item => item!["id"]!.GetValue<string>()).ToArray());
        foreach (var boundary in boundaries)
        {
            Assert.AreEqual(0, boundary!["dependencies"]!.AsArray().Count);
        }
    }

    [TestMethod]
    public async Task Execute_ExposesModuleBoundaryBindingsAndComponentBinding()
    {
        var data = await Execute(
            "{ modules(id: \"module\") { boundaries { id targetBoundaryId } layers { componentTypes { components { boundaryBinding { id targetBoundaryId } } } } } }");

        var module = data["modules"]!.AsArray()[0]!;
        CollectionAssert.AreEquivalent(
            new[] { "shared", "composition", "boundary", "internal", "external" },
            module["boundaries"]!.AsArray()
                .Select(item => item!["id"]!.GetValue<string>()).ToArray());

        var component = module["layers"]![0]!["componentTypes"]!
            .AsArray()
            .SelectMany(type => type!["components"]!.AsArray())
            .Single(item => item!["boundaryBinding"] is not null);
        Assert.AreEqual("boundary",
            component!["boundaryBinding"]!["id"]!.GetValue<string>());
        Assert.AreEqual("boundary",
            component["boundaryBinding"]!["targetBoundaryId"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task Execute_ReportsUnknownFieldsWithTheOwningType()
    {
        var errors = await ExecuteErrors("{ modules { missing } }");

        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0], "missing");
        StringAssert.Contains(errors[0], "Module");
    }

    [TestMethod]
    public async Task Execute_ExposesTheModelKeyOnIdentifiedItems()
    {
        var data = await Execute("{ modules(id: \"module\") { key layers(id: \"layer\") { key componentTypes(id: \"repository\") { key components(id: \"user-repository\") { key } } } } }");

        var module = data["modules"]!.AsArray()[0]!;
        Assert.AreEqual("@MODULES/module", module["key"]!.GetValue<string>());
        var layer = module["layers"]!.AsArray()[0]!;
        Assert.AreEqual("@MODULES/module/@LAYERS/layer", layer["key"]!.GetValue<string>());
        var componentType = layer["componentTypes"]!.AsArray()[0]!;
        Assert.AreEqual(
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository",
            componentType["key"]!.GetValue<string>());
        var component = componentType["components"]!.AsArray()[0]!;
        Assert.AreEqual(
            "@MODULES/module/@LAYERS/layer/@COMPONENTTYPES/repository/@COMPONENTS/user-repository",
            component["key"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task Execute_RejectsMutationsAndMalformedDocuments()
    {
        var errors = await ExecuteErrors("mutation { modules { id } }");
        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0].ToLowerInvariant(), "mutation");

        Assert.IsNotEmpty(await ExecuteErrors("{ modules { id }"));
        Assert.IsNotEmpty(await ExecuteErrors("{ modules }"));
        Assert.IsNotEmpty(await ExecuteErrors("{ modules { id { value } } }"));
    }

    [TestMethod]
    public async Task Execute_SupportsFragmentsAndVariables()
    {
        var data = await Execute("""
            query ModuleNames($id: String) {
              modules(id: $id) { ...ModuleIdentity }
            }

            fragment ModuleIdentity on Module {
              id
              name
            }
            """,
            variables: new JsonObject { ["id"] = "billing" });

        var modules = data["modules"]!.AsArray();
        Assert.AreEqual(1, modules.Count);
        Assert.AreEqual("billing", modules[0]!["id"]!.GetValue<string>());
        Assert.AreEqual("billing", modules[0]!["name"]!.GetValue<string>());
    }

    private static async Task<JsonObject> Execute(string query, JsonObject? variables = null) =>
        await Execute(TestArchitecture.CreateMemoryRepository(), query, variables);

    private static async Task<JsonObject> Execute(
        IModuleRepository repository,
        string query,
        JsonObject? variables = null)
    {
        var (data, errors) = await ExecuteCore(repository, query, variables);
        Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        return data!;
    }

    private static async Task<List<string>> ExecuteErrors(string query)
    {
        var (_, errors) = await ExecuteCore(TestArchitecture.CreateMemoryRepository(), query, null);
        return errors;
    }

    private static async Task<(JsonObject? Data, List<string> Errors)> ExecuteCore(
        IModuleRepository repository,
        string query,
        JsonObject? variables)
    {
        var services = new ServiceCollection();
        services.AddSingleton<GetArchitectureModel>(
            new GetArchitectureModel(
                repository,
                TestArchitecture.CreateMemoryBoundaryRepository()));
        services.AddGraphQLServer().AddArchitectureModelQuery();
        await using var provider = services.BuildServiceProvider();

        var executor = await provider.GetRequiredService<IRequestExecutorProvider>()
            .GetExecutorAsync(ISchemaDefinition.DefaultName, CancellationToken.None);
        var builder = OperationRequestBuilder.New().SetDocument(query);
        if (variables is not null)
        {
            builder.SetVariableValues(JsonDocument.Parse(variables.ToJsonString()));
        }

        await using var result = await executor.ExecuteAsync(builder.Build());
        var document = JsonNode.Parse(result.ToJson(withIndentations: true))!.AsObject();
        var errors = document["errors"] is { } errorNodes
            ? errorNodes.AsArray()
                .Select(error => error?["message"]?.GetValue<string>() ?? "Unknown error.")
                .ToList()
            : [];
        return (document["data"]?.AsObject(), errors);
    }
}

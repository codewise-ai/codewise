using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class McpDocumentationResourceTests
{
    [TestMethod]
    public void GuideResource_PointsToAllThreeStageResources()
    {
        var guide = CodewiseDocumentationResources.ReadGuide();

        StringAssert.Contains(guide, CodewiseDocumentationResources.ArchitectureDesignUri);
        StringAssert.Contains(guide, CodewiseDocumentationResources.SystemDesignUri);
        StringAssert.Contains(guide, CodewiseDocumentationResources.DevelopmentUri);
        StringAssert.Contains(guide, "query_model");
        StringAssert.Contains(guide, "read_specification");
    }

    [TestMethod]
    public void ReadSpecification_UnknownKey_ReportsInvalidModelKey()
    {
        var (model, _) = CreateModel();

        var exception = Assert.ThrowsExactly<McpException>(() =>
            SpecificationReadTools.ReadSpecification(
                "@MODULES/missing",
                new GetSpecification(new InMemorySpecificationStore()),
                model,
                new EmptyRecipeStore()));

        StringAssert.Contains(exception.Message, "not a valid model key");
    }

    [TestMethod]
    public void ReadSpecification_ExistingItemWithoutSidecar_ReportsMissingSpecification()
    {
        var (model, _) = CreateModel();

        var exception = Assert.ThrowsExactly<McpException>(() =>
            SpecificationReadTools.ReadSpecification(
                "@MODULES/module",
                new GetSpecification(new InMemorySpecificationStore()),
                model,
                new EmptyRecipeStore()));

        StringAssert.Contains(exception.Message, "No specification is registered");
    }

    [TestMethod]
    public void ReadSpecification_ExistingSidecar_ReturnsContentAndHash()
    {
        var (model, store) = CreateModel();
        var created = store.Create("@MODULES/module", "# Module\n");

        var asset = SpecificationReadTools.ReadSpecification(
            "@MODULES/module",
            new GetSpecification(store),
            model,
            new EmptyRecipeStore());

        Assert.AreEqual("# Module\n", asset.Content);
        Assert.AreEqual(created.Sha256, asset.Sha256);
    }

    private static (GetArchitectureModel Model, InMemorySpecificationStore Store) CreateModel()
    {
        var modules = TestArchitecture.CreateMemoryRepository();
        var boundaries = TestArchitecture.CreateMemoryBoundaryRepository();
        return (new GetArchitectureModel(modules, boundaries), new InMemorySpecificationStore());
    }

    private sealed class InMemorySpecificationStore : IModelItemSpecificationStore
    {
        private readonly Dictionary<string, SpecificationAsset> _assets = new(StringComparer.Ordinal);

        public bool Exists(string key) => _assets.ContainsKey(key);

        public SpecificationAsset Read(string key) =>
            _assets.TryGetValue(key, out var asset)
                ? asset
                : throw new SpecificationAssetNotFoundException(key);

        public SpecificationAsset Create(string key, string content)
        {
            var asset = new SpecificationAsset(content, $"sha-{_assets.Count + 1}");
            _assets[key] = asset;
            return asset;
        }

        public SpecificationAsset Update(string key, SpecificationUpdate update) =>
            throw new NotSupportedException();

        public void Delete(string key) => _assets.Remove(key);
    }

    private sealed class EmptyRecipeStore : IRecipeStore
    {
        public IReadOnlyList<Recipe> List(string? query = null) => [];

        public Recipe? Find(string recipeId) => null;

        public void Save(Recipe recipe) => throw new NotSupportedException();
    }

    [TestMethod]
    public void ArchitectureDesignResource_ContainsKnowledgeAndWorkflow()
    {
        var content = CodewiseDocumentationResources.ReadArchitectureDesign();

        StringAssert.Contains(content, "apply_architecture");
        StringAssert.Contains(content, "read_component_type_context");
        StringAssert.Contains(content, "requiresTemplate");
        StringAssert.Contains(content, "componentType");
        StringAssert.Contains(content, "capability");
    }

    [TestMethod]
    public void SystemDesignResource_ContainsKnowledgeAndWorkflow()
    {
        var content = CodewiseDocumentationResources.ReadSystemDesign();

        StringAssert.Contains(content, "apply_system_design");
        StringAssert.Contains(content, "write_component");
        StringAssert.Contains(content, "boundaryBindingId");
        StringAssert.Contains(content, "capability");
    }

    [TestMethod]
    public void DevelopmentResource_ContainsKnowledgeAndWorkflow()
    {
        var content = CodewiseDocumentationResources.ReadDevelopment();

        StringAssert.Contains(content, "preview_component");
        StringAssert.Contains(content, "write_component");
        StringAssert.Contains(content, "check_component_source_sync");
        StringAssert.Contains(content, "set_placeholder_value");
        StringAssert.Contains(content, "recipe");
    }

    [TestMethod]
    public void AgentInstruction_PointsToTheWrapperGuideResource()
    {
        StringAssert.Contains(
            CodewiseDocumentationResources.AgentInstruction,
            CodewiseDocumentationResources.GuideUri);
    }
}

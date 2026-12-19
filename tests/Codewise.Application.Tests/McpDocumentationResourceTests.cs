using Codewise.Cli.Shared.Mcp;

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
    }

    [TestMethod]
    public void ArchitectureDesignResource_ContainsKnowledgeAndWorkflow()
    {
        var content = CodewiseDocumentationResources.ReadArchitectureDesign();

        StringAssert.Contains(content, "apply_architecture");
        StringAssert.Contains(content, "get_component_type_context");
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

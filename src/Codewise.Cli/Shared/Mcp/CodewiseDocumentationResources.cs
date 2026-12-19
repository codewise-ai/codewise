using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// Read-only MCP resources that teach an agent how to work with the workspace: one wrapper
/// guide and one merged knowledge-and-workflow resource per stage. The guide is the entry point
/// and points to the three stage resources.
/// </summary>
[McpServerResourceType]
public sealed class CodewiseDocumentationResources
{
    public const string GuideUri = "codewise://docs/guide";
    public const string ArchitectureDesignUri = "codewise://docs/architecture-design";
    public const string SystemDesignUri = "codewise://docs/system-design";
    public const string DevelopmentUri = "codewise://docs/development";

    public const string AgentInstruction =
        "This project uses Codewise via MCP. Before designing or changing code, read the Codewise guide resource "
        + "`codewise://docs/guide` via your MCP client's resources/read and follow the workflow and stage resources it references.";

    private static readonly Lazy<string> Guide = new(() => Load("guide.md"));
    private static readonly Lazy<string> ArchitectureDesign = new(() => Load("architecture-design.md"));
    private static readonly Lazy<string> SystemDesign = new(() => Load("system-design.md"));
    private static readonly Lazy<string> Development = new(() => Load("development.md"));

    [McpServerResource(UriTemplate = GuideUri, Name = "Codewise guide", MimeType = "text/markdown")]
    [Description(
        "Entry point for authoring in Codewise: read this first. Summarizes the three stages "
        + "(architecture design, system design, development), shared rules, and the stage resources to read next.")]
    public static string ReadGuide() => Guide.Value;

    [McpServerResource(UriTemplate = ArchitectureDesignUri, Name = "Architecture design guide", MimeType = "text/markdown")]
    [Description(
        "Architecture design stage: knowledge and workflow for architectures, layers, component types, "
        + "placeholders, templates, inheritance, and capability types with slots.")]
    public static string ReadArchitectureDesign() => ArchitectureDesign.Value;

    [McpServerResource(UriTemplate = SystemDesignUri, Name = "System design guide", MimeType = "text/markdown")]
    [Description(
        "System design stage: knowledge and workflow for boundaries, modules, boundary bindings, "
        + "components, and capabilities that fill slots.")]
    public static string ReadSystemDesign() => SystemDesign.Value;

    [McpServerResource(UriTemplate = DevelopmentUri, Name = "Development guide", MimeType = "text/markdown")]
    [Description(
        "Development stage: knowledge and workflow for placeholder values, previewing templates, "
        + "writing and registering source files, checking source sync, specifications, and recipes.")]
    public static string ReadDevelopment() => Development.Value;

    private static string Load(string fileName)
    {
        var assembly = typeof(CodewiseDocumentationResources).Assembly;
        var resourceName = $"Codewise.Documentation.{fileName}";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded documentation resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

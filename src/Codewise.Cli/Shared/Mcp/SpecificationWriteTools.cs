using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// MCP write access to a model item's Markdown specification. The write is the same use case
/// as the HTTP endpoint, so the SHA-256 concurrency rule is identical: omit the expected hash
/// to create, pass the current hash to update.
/// </summary>
[McpServerToolType]
public sealed class SpecificationWriteTools
{
    [McpServerTool, Description(
        "Creates or updates the Markdown specification of any model item by its stable model key. "
        + "Omit expectedSha256 to create; pass the sha256 returned by the codewise://specifications/{key} "
        + "resource (or the earlier write) to update. A stale or missing expected hash is rejected as a "
        + "conflict. Returns the new sha256.")]
    public static string WriteSpecification(
        [Description("Stable model key from query_model, e.g. @MODULES/...")]
        string key,
        [Description("The Markdown content of the specification.")]
        string content,
        SetSpecification handler,
        [Description("Current sha256; omit to create a new specification.")]
        string? expectedSha256 = null) =>
        handler.Execute(new SetSpecificationRequest(
                key,
                new SpecificationUpdate(content, expectedSha256)))
            .Match(
                sha256 => sha256
                    ?? throw new InvalidOperationException(
                        "The specification write returned no hash."),
                error => throw new InvalidOperationException(
                    $"{error.Subject}: {error.Message}"));
}

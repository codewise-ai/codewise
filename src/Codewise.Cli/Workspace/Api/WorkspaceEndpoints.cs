using Codewise.Cli.Shared.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Workspace.Api;

public static class WorkspaceEndpoints
{
    public static void Map(IEndpointRouteBuilder api, string sourceDirectory, string mcpEndpoint)
    {
        api.MapGet("/api/workspace", () => new
        {
            sourceDirectory,
            mcpEndpoint,
            agentInstruction = CodewiseDocumentationResources.AgentInstruction
        });
        GetSourceFileCoverageEndpoint.Map(api);
    }
}

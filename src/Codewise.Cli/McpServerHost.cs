using Codewise.Cli.SoftwareArchitecture.Mcp;
using Codewise.Cli.ReadModel.Mcp;
using Codewise.Cli.Development.Mcp;
using Codewise.Cli.Recipes.Mcp;
using Codewise.Cli.Shared.Mcp;
using Codewise.Cli.SystemDesign.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace Codewise.Cli;

public static class McpServerHost
{
    public static async Task RunAsync(string? sourceDirectory = null)
    {
        var wiring = CodewiseCliWiring.Create();
        var workspace = wiring.OpenArchitectureWorkspace.Execute(
            new(sourceDirectory, Environment.CurrentDirectory));

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.AddConsole(options =>
        {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });
        builder.Services.AddCodewise(new CodewiseServiceOptions(
            workspace.SourceDirectory,
            Path.Combine(workspace.DataDirectory, "specifications"),
            workspace.DataDirectory,
            workspace.Repository,
            workspace.BoundaryCatalogRepository));
        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithResources<CodewiseDocumentationResources>()
            .WithTools<ComponentTemplateTools>()
            .WithTools<ModelQueryTools>()
            .WithTools<ComponentAuthoringTools>()
            .WithTools<RecipeTools>()
            .WithTools<CapabilityWriteTools>()
            .WithTools<Codewise.Cli.Shared.Authoring.ApplyTools>()
            .WithTools<SpecificationReadTools>()
            .WithTools<SpecificationWriteTools>();

        await builder.Build().RunAsync();
    }
}

using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Codewise.Cli.SoftwareArchitecture.Api;
using Codewise.Cli.SoftwareArchitecture.Mcp;
using Codewise.Cli.ReadModel.Api;
using Codewise.Cli.ReadModel.Mcp;
using Codewise.Cli.Development.Api;
using Codewise.Cli.Development.Mcp;
using Codewise.Cli.Recipes.Api;
using Codewise.Cli.Recipes.Mcp;
using Codewise.Cli.Shared.Api;
using Codewise.Cli.Shared.Mcp;
using Codewise.Cli.SystemDesign.Api;
using Codewise.Cli.SystemDesign.Mcp;
using Codewise.Cli.Workspace.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;

namespace Codewise.Cli;

public static class CodewiseWebHost
{
    public static async Task RunAsync(ArchitectureWorkspace workspace)
    {
        var sourcePath = workspace.SourceDirectory;
        var dataDirectoryPath = workspace.DataDirectory;
        var configuration = workspace.Configuration;

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
        });
        builder.WebHost.ConfigureKestrel(options => options.ListenLocalhost(configuration.Port));
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
        builder.Services.AddCodewise(new CodewiseServiceOptions(
            sourcePath,
            Path.Combine(dataDirectoryPath, "specifications"),
            dataDirectoryPath,
            workspace.Repository,
            workspace.BoundaryCatalogRepository));
        builder.Services.AddMcpServer()
            .WithHttpTransport()
            .WithResources<ModelItemSpecificationResources>()
            .WithResources<CodewiseDocumentationResources>()
            .WithTools<ComponentTemplateTools>()
            .WithTools<ComponentTypeAssetTools>()
            .WithTools<LayerAssetTools>()
            .WithTools<ModuleAssetTools>()
            .WithTools<ModelQueryTools>()
            .WithTools<BoundaryAssetTools>()
            .WithTools<CapabilityTypeAssetTools>()
            .WithTools<ComponentAuthoringTools>()
            .WithTools<ComponentAssetTools>()
            .WithTools<RecipeTools>()
            .WithTools<CapabilityWriteTools>()
            .WithTools<CapabilityAssetTools>()
            .WithTools<Codewise.Cli.Shared.Authoring.ApplyTools>()
            .WithTools<SpecificationWriteTools>();

        await using var app = builder.Build();
        var api = app.MapGroup(string.Empty);
        api.AddEndpointFilter<ApplicationResultFilter>();
        var uiUrl = $"http://localhost:{configuration.Port}/";
        var mcpUrl = $"http://localhost:{configuration.Port}/mcp";
        app.UseDefaultFiles();
        app.UseStaticFiles();
        WorkspaceEndpoints.Map(api, sourcePath, mcpUrl);
        ArchitectureGraphQlEndpoint.Map(api);
        app.MapGraphQL("/graphql");
        SpecificationEndpoints.Map(api);
        ArchitectureEndpoints.Map(api);
        ModuleEndpoints.Map(api);
        BoundaryEndpoints.Map(api);
        CapabilityTypeEndpoints.Map(api);
        LayerEndpoints.Map(api);
        ComponentTypeEndpoints.Map(api);
        ComponentEndpoints.Map(api);
        RecipeEndpoints.Map(api);
        CapabilityEndpoints.Map(api);
        api.MapFallbackToFile("index.html");
        api.MapMcp("/mcp");

        await app.StartAsync();
        Console.WriteLine($"Codewise UI: {uiUrl}");
        Console.WriteLine($"MCP endpoint: {mcpUrl}");
        try
        {
            Process.Start(new ProcessStartInfo(uiUrl) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            Console.Error.WriteLine($"Could not open a browser automatically. Navigate to {uiUrl}");
        }

        await app.WaitForShutdownAsync();
    }
}

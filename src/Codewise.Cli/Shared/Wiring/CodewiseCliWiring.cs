using Codewise.Infrastructure.BoundaryCatalog;
using Codewise.Infrastructure.Development;

namespace Codewise.Cli.Shared.Wiring;

/// <summary>
/// Composition root for the CLI process: constructs the infrastructure adapters once and
/// wires them into the application use cases consumed by the commands and hosts. The hosts
/// (web, MCP) and commands (init, verify) never touch adapters directly.
/// </summary>
public sealed class CodewiseCliWiring
{
    private CodewiseCliWiring(
        IProjectLayout layout,
        InitializeWorkspace initializeWorkspace,
        VerifyArchitecture verifyArchitecture,
        OpenArchitectureWorkspace openArchitectureWorkspace)
    {
        Layout = layout;
        InitializeWorkspace = initializeWorkspace;
        VerifyArchitecture = verifyArchitecture;
        OpenArchitectureWorkspace = openArchitectureWorkspace;
    }

    public IProjectLayout Layout { get; }

    public InitializeWorkspace InitializeWorkspace { get; }

    public VerifyArchitecture VerifyArchitecture { get; }

    public OpenArchitectureWorkspace OpenArchitectureWorkspace { get; }

    public static CodewiseCliWiring Create()
    {
        var layout = new RepositoryLayoutLocator();
        var configurations = new YamlCodewiseConfigurationStore();
        var models = new JsonArchitectureStore();
        var boundaries = new JsonBoundaryCatalogStore();
        var ignorePolicies = new FileSystemIgnorePolicyFileStore();
        var initializeWorkspace = new InitializeWorkspace(
            layout, configurations, models, boundaries, ignorePolicies);
        return new CodewiseCliWiring(
            layout,
            initializeWorkspace,
            new VerifyArchitecture(
                layout, configurations, models, new PlaceholderValueStoreFactory()),
            new OpenArchitectureWorkspace(
                layout, configurations, models, boundaries, initializeWorkspace));
    }
}

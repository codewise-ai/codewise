
namespace Codewise.Cli.Workspace.Terminal;

/// <summary>
/// Terminal handler that opens the architecture workspace for the `run` and `mcp` commands.
/// The hosts themselves are started by the Program dispatcher; this handler only resolves
/// the workspace, creating an empty model when it does not exist yet.
/// </summary>
public static class OpenArchitectureWorkspaceHandler
{
    public static ArchitectureWorkspace Run(string[] args, CodewiseCliWiring wiring) =>
        wiring.OpenArchitectureWorkspace.Execute(
            new(args.Length == 2 ? args[1] : null, Environment.CurrentDirectory));
}

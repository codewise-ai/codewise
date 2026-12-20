using Codewise.Cli.Updates;
using Codewise.Cli.Workspace.Terminal;

namespace Codewise.Cli;

/// <summary>
/// The terminal dispatcher: maps the command line to its handler and hosts, prints usage for
/// unknown or malformed commands, and owns the process exit code.
/// </summary>
public static class TerminalCommand
{
    public static async Task RunAsync(string[] args)
    {
        var command = args.FirstOrDefault();
        if (command is "--help" or "-h" or "help")
        {
            PrintUsage();
            return;
        }

        if (command is "--version" or "-v" or "version")
        {
            var full = args.Skip(1).Any(argument =>
                string.Equals(argument, "--full", StringComparison.OrdinalIgnoreCase));
            Console.WriteLine($"{VersionInfo.ProductName} {VersionInfo.Format(full)}");
            return;
        }

        var name = command?.ToLowerInvariant();
        if (name == "update")
        {
            Environment.ExitCode = await UpdateCommand.RunAsync(args);
            return;
        }

        if (name is not ("init" or "run" or "mcp" or "verify"))
        {
            PrintUsage();
            Environment.ExitCode = command is null ? 0 : 1;
            return;
        }

        if (args.Length > 2)
        {
            PrintUsage();
            Environment.ExitCode = 1;
            return;
        }

        var wiring = CodewiseCliWiring.Create();
        Environment.ExitCode = name switch
        {
            "init" => InitializeWorkspaceHandler.Run(args, wiring),
            "verify" => VerifyArchitectureHandler.Run(args, wiring),
            "run" => await RunWebAsync(args, wiring),
            _ => await RunMcpAsync(args, wiring)
        };
    }

    private static async Task<int> RunWebAsync(string[] args, CodewiseCliWiring wiring)
    {
        try
        {
            await CodewiseWebHost.RunAsync(OpenArchitectureWorkspaceHandler.Run(args, wiring));
            return 0;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static async Task<int> RunMcpAsync(string[] args, CodewiseCliWiring wiring)
    {
        try
        {
            await McpServerHost.RunAsync(args.Length == 2 ? Path.GetFullPath(args[1]) : null);
            return 0;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    /// <summary>The failures the terminal reports as a message instead of crashing.</summary>
    private static bool IsRecoverable(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException;

    private static void PrintUsage() =>
        Console.WriteLine("Usage: codewise [--version [--full] | init [source-directory] | run [source-directory] | mcp [source-directory] | verify [source-directory] | update [--check] [--channel stable|beta|alpha] [--version <semver>]]");
}

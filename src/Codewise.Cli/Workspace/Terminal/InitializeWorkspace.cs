
namespace Codewise.Cli.Workspace.Terminal;

/// <summary>
/// Terminal handler for the `codewise init` command: prompts for the settings, then runs the
/// InitializeWorkspace use case once and reports the outcome.
/// </summary>
public static class InitializeWorkspaceHandler
{
    public static int Run(string[] args, CodewiseCliWiring wiring)
    {
        var sourceDirectory = args.Length == 2
            ? Path.GetFullPath(args[1])
            : wiring.Layout.FindRepositoryDirectory(Environment.CurrentDirectory);
        Console.Write($"Codewise data directory [{CodewiseConfiguration.DefaultCodewiseDirectory}] (relative to this directory): ");
        var codewiseDirectory = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(codewiseDirectory))
        {
            codewiseDirectory = CodewiseConfiguration.DefaultCodewiseDirectory;
        }

        try
        {
            Console.Write($"UI, API, and MCP localhost port [{CodewiseConfiguration.DefaultPort}]: ");
            var port = ReadPort(Console.ReadLine(), CodewiseConfiguration.DefaultPort);
            var result = wiring.InitializeWorkspace.Execute(new(sourceDirectory, port, codewiseDirectory));
            Console.WriteLine($"Initialized Codewise in '{result.SourceDirectory}'. Configuration: {result.ConfigurationPath}");
            Console.WriteLine("Start it with: dotnet run --project src/Codewise.Cli -- run");
            return 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static int ReadPort(string? input, int defaultPort)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return defaultPort;
        }

        if (!int.TryParse(input, out var port) || port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Port must be an integer between 1 and 65535.");
        }

        return port;
    }
}


namespace Codewise.Cli.Workspace.Terminal;

/// <summary>
/// Terminal handler for the `codewise verify` command: runs the VerifyArchitecture use case
/// and reports the outcome. It never creates a workspace.
/// </summary>
public static class VerifyArchitectureHandler
{
    public static int Run(string[] args, CodewiseCliWiring wiring)
    {
        try
        {
            wiring.VerifyArchitecture.Execute(
                new(args.Length == 2 ? args[1] : null, Environment.CurrentDirectory));
            return 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }
}

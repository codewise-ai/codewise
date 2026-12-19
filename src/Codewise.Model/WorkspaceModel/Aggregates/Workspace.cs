using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>
/// The workspace aggregate: the project root, the Codewise data directory, and the ignore
/// policy that decides which project files are in scope. It owns configuration and rules, not
/// the file inventory itself.
/// </summary>
public sealed class Workspace
{
    private Workspace(
        string rootDirectory,
        string dataDirectory,
        bool ignoreFileExists,
        IgnoreRuleSet ignoreRules)
    {
        RootDirectory = rootDirectory;
        DataDirectory = dataDirectory;
        IgnoreFileExists = ignoreFileExists;
        IgnoreRules = ignoreRules;
    }

    public string RootDirectory { get; }
    public string DataDirectory { get; }
    public bool IgnoreFileExists { get; private set; }
    public IgnoreRuleSet IgnoreRules { get; private set; }

    public static Workspace Create(
        string rootDirectory,
        string dataDirectory,
        bool ignoreFileExists,
        string? ignoreContent,
        bool caseSensitive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

        return new Workspace(
            Normalize(rootDirectory),
            Normalize(dataDirectory),
            ignoreFileExists,
            IgnoreRuleSet.Parse(ignoreContent, caseSensitive));
    }

    public void ReplaceIgnoreRules(bool ignoreFileExists, string? content, bool caseSensitive)
    {
        IgnoreFileExists = ignoreFileExists;
        IgnoreRules = IgnoreRuleSet.Parse(content, caseSensitive);
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimEnd('/');
}

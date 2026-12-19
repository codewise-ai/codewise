using System.Security.Cryptography;
using System.Text;
namespace Codewise.Infrastructure.Shared;

public sealed class FileSystemProjectSourceFileReader(string projectDirectory) : IProjectSourceFileReader
{
    private readonly string _projectDirectory = Path.GetFullPath(projectDirectory);

    public bool PathComparisonIsCaseSensitive => !OperatingSystem.IsWindows();

    public bool Exists(string projectRelativePath)
    {
        var path = Resolve(projectRelativePath);
        return File.Exists(path);
    }

    public string GetCanonicalRelativePath(string projectRelativePath) =>
        Path.GetRelativePath(_projectDirectory, Resolve(projectRelativePath)).Replace(Path.DirectorySeparatorChar, '/');

    public ProjectSourceFile Read(string projectRelativePath)
    {
        var path = Resolve(projectRelativePath);
        var bytes = File.ReadAllBytes(path);
        var content = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
            .GetString(bytes);
        return new ProjectSourceFile(content, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    public string ComputeSha256(string projectRelativePath) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Resolve(projectRelativePath))));

    private string Resolve(string projectRelativePath)
    {
        if (string.IsNullOrWhiteSpace(projectRelativePath) || Path.IsPathRooted(projectRelativePath))
        {
            throw new ArgumentException("Source path must be relative to the project directory.", nameof(projectRelativePath));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_projectDirectory, projectRelativePath));
        var rootPrefix = _projectDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? _projectDirectory
            : _projectDirectory + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(rootPrefix, comparison))
        {
            throw new ArgumentException("Source path escapes the project directory.", nameof(projectRelativePath));
        }

        var current = _projectDirectory;
        foreach (var segment in Path.GetRelativePath(_projectDirectory, fullPath).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if ((Directory.Exists(current) || File.Exists(current))
                && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new ArgumentException("Source path traverses a symbolic link or reparse point.", nameof(projectRelativePath));
            }
        }
        return fullPath;
    }
}

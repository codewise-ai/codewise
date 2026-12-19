using System.Security.Cryptography;
using System.Text;
namespace Codewise.Infrastructure.Shared;

public sealed class FileSystemProjectFileReader : IProjectFileReader
{
    private const int MaxBytes = 256 * 1024;
    private readonly string _projectDirectory;

    public FileSystemProjectFileReader(string projectDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        _projectDirectory = Path.GetFullPath(projectDirectory);
    }

    public bool Exists(string relativePath) => Resolve(relativePath) is not null;

    public ProjectFileContent? Read(string relativePath)
    {
        var path = Resolve(relativePath);
        if (path is null)
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buffer = new byte[MaxBytes + 1];
            var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            var isTruncated = read > MaxBytes;
            var bytes = read > MaxBytes ? buffer[..MaxBytes] : buffer[..read];
            if (Array.IndexOf(bytes, (byte)0) >= 0)
            {
                return null;
            }

            var content = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes);
            return new ProjectFileContent(content, Convert.ToHexString(SHA256.HashData(bytes)), isTruncated);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return null;
        }
    }

    private string? Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
        {
            return null;
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(Path.Combine(_projectDirectory, relativePath));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        var rootPrefix = _projectDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? _projectDirectory
            : _projectDirectory + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(rootPrefix, comparison))
        {
            return null;
        }

        if (!File.Exists(fullPath) || (File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
        {
            return null;
        }

        return fullPath;
    }
}

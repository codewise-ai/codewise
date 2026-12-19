using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

using Codewise.Application;

namespace Codewise.Infrastructure.Shared;

/// <summary>
/// Path-based file primitives for one storage root. This is an infrastructure-only type: the
/// application addresses assets by model identity and never sees a path.
/// </summary>
internal sealed class AssetFileStore(string rootDirectory)
{
    private static readonly ConcurrentDictionary<string, object> PathLocks = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private readonly string _rootDirectory = Path.GetFullPath(rootDirectory);

    public bool Exists(string relativePath) => File.Exists(ResolvePath(relativePath));

    public SpecificationAsset Read(string relativePath, string asset)
    {
        var path = ResolvePath(relativePath);
        if (!File.Exists(path))
        {
            throw new SpecificationAssetNotFoundException(asset);
        }

        var bytes = File.ReadAllBytes(path);
        var content = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
            .GetString(bytes);
        return new SpecificationAsset(content, Hash(bytes));
    }

    public SpecificationAsset Create(string relativePath, string content, string asset)
    {
        var path = ResolvePath(relativePath);
        using var mutex = CreatePathMutex(path);
        WaitForMutex(mutex);
        try
        {
            lock (PathLocks.GetOrAdd(path, _ => new object()))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temporaryPath = TemporaryPath(path);
                try
                {
                    WriteTemporary(temporaryPath, content);
                    try
                    {
                        File.Move(temporaryPath, path);
                    }
                    catch (IOException) when (File.Exists(path))
                    {
                        throw new SpecificationAssetAlreadyExistsException(asset);
                    }
                }
                finally
                {
                    DeleteTemporary(temporaryPath);
                }
            }
        }
        finally
        {
            mutex.ReleaseMutex();
        }

        return CreateAsset(content);
    }

    /// <summary>Writes the asset, creating or overwriting it as needed.</summary>
    public SpecificationAsset Overwrite(string relativePath, string content, string asset)
    {
        var path = ResolvePath(relativePath);
        using var mutex = CreatePathMutex(path);
        WaitForMutex(mutex);
        try
        {
            lock (PathLocks.GetOrAdd(path, _ => new object()))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temporaryPath = TemporaryPath(path);
                try
                {
                    WriteTemporary(temporaryPath, content);
                    File.Move(temporaryPath, path, overwrite: true);
                }
                finally
                {
                    DeleteTemporary(temporaryPath);
                }
            }
        }
        finally
        {
            mutex.ReleaseMutex();
        }

        return CreateAsset(content);
    }

    public SpecificationAsset Update(string relativePath, string content, string expectedSha256, string asset)
    {
        var path = ResolvePath(relativePath);
        using var mutex = CreatePathMutex(path);
        WaitForMutex(mutex);
        try
        {
            lock (PathLocks.GetOrAdd(path, _ => new object()))
            {
                if (!File.Exists(path))
                {
                    throw new SpecificationAssetNotFoundException(asset);
                }

                EnsureUnchanged(path, expectedSha256, asset);
                var temporaryPath = TemporaryPath(path);
                try
                {
                    WriteTemporary(temporaryPath, content);
                    File.Move(temporaryPath, path, overwrite: true);
                }
                finally
                {
                    DeleteTemporary(temporaryPath);
                }
            }
        }
        finally
        {
            mutex.ReleaseMutex();
        }

        return CreateAsset(content);
    }

    public void Delete(string relativePath)
    {
        var path = ResolvePath(relativePath);
        using var mutex = CreatePathMutex(path);
        WaitForMutex(mutex);
        try
        {
            lock (PathLocks.GetOrAdd(path, _ => new object()))
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    public string ResolvePath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException(
                "Asset paths must be relative to the storage root.", nameof(relativePath));
        }

        var path = Path.GetFullPath(Path.Combine(_rootDirectory, relativePath));
        var prefix = _rootDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? _rootDirectory
            : _rootDirectory + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!path.StartsWith(prefix, comparison))
        {
            throw new ArgumentException(
                "Asset path escapes the storage root.", nameof(relativePath));
        }

        var current = _rootDirectory;
        RejectReparsePoint(current);
        foreach (var segment in Path.GetRelativePath(_rootDirectory, path).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            RejectReparsePoint(current);
        }

        return path;
    }

    public void EnsureUnchanged(string path, string expectedSha256, string asset)
    {
        var existingHash = Hash(File.ReadAllBytes(path));
        if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(existingHash),
                Convert.FromHexString(expectedSha256)))
        {
            throw new SpecificationAssetConflictException(asset);
        }
    }

    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static string TemporaryPath(string path) =>
        Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");

    private static void WriteTemporary(string path, string content) =>
        File.WriteAllText(path, content, new UTF8Encoding(false));

    private static void DeleteTemporary(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void RejectReparsePoint(string path)
    {
        if ((Directory.Exists(path) || File.Exists(path))
            && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new ArgumentException(
                "Storage assets cannot traverse symbolic links or reparse points.", nameof(path));
        }
    }

    private static Mutex CreatePathMutex(string path) =>
        new(false, $"Codewise.Specifications.{Hash(Encoding.UTF8.GetBytes(path.ToUpperInvariant()))}");

    private static void WaitForMutex(Mutex mutex)
    {
        try
        {
            mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
        }
    }

    private static SpecificationAsset CreateAsset(string content) =>
        new(content, Hash(Encoding.UTF8.GetBytes(content)));
}

namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Resolves the shared placeholder-value store for a workspace after its configuration has
/// been read. Long-running hosts pass an already configured store; verification-style callers
/// receive the data directory at execution time.
/// </summary>
public interface IPlaceholderValueStoreFactory
{
    IPlaceholderValueStore Create(string specificationsDirectory, string dataDirectory);
}

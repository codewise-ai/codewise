namespace Codewise.Application.Workspace.Ports;

/// <summary>Controls the lifecycle of the persisted architecture model inside a data directory.</summary>
public interface IArchitectureModelStore
{
    /// <summary>Writes an empty architecture model, creating the data directory when needed.</summary>
    void CreateEmpty(string dataDirectory);

    /// <summary>
    /// Returns a repository for the existing model; loading the model fails when it does not
    /// exist, so verification never creates anything.
    /// </summary>
    IModuleRepository Open(string dataDirectory);

    /// <summary>
    /// Returns a repository for the model, creating an empty model when it is missing. This
    /// is the long-running hosts' bootstrap path.
    /// </summary>
    IModuleRepository OpenOrCreate(string dataDirectory);
}

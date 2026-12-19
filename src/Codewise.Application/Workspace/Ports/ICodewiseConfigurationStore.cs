namespace Codewise.Application.Workspace.Ports;

/// <summary>
/// Persists the workspace configuration for a source directory. The file format and name
/// belong to the adapter; this port only defines the lifecycle and validation rules.
/// </summary>
public interface ICodewiseConfigurationStore
{
    /// <summary>Returns whether the configuration file exists for the source directory.</summary>
    bool Exists(string sourceDirectory);

    /// <summary>Returns the full path of the configuration file for the source directory.</summary>
    string GetConfigurationPath(string sourceDirectory);

    /// <summary>
    /// Parses the configuration file, failing when the workspace is not initialized or the
    /// settings are invalid.
    /// </summary>
    CodewiseConfiguration Read(string sourceDirectory);

    /// <summary>Creates the configuration file, refusing to overwrite an existing one.</summary>
    void WriteNew(string sourceDirectory, CodewiseConfiguration configuration);
}

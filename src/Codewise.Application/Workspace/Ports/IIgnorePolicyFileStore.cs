namespace Codewise.Application.Workspace.Ports;

/// <summary>Creates the workspace ignore policy file inside the data directory.</summary>
public interface IIgnorePolicyFileStore
{
    /// <summary>Writes the default ignore policy when the file does not exist yet.</summary>
    void EnsureDefault(string dataDirectory, string codewiseDirectory);
}

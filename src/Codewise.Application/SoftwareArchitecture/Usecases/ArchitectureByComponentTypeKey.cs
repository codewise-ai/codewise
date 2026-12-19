namespace Codewise.Application.SoftwareArchitecture.Usecases;

/// <summary>
/// Resolves the architecture that owns a component type. Component types are defined in the
/// standalone architecture, so a key resolves to the architecture directly.
/// </summary>
internal static class ArchitectureByComponentTypeKey
{
    public static Architecture Resolve(
        IArchitectureRepository architectures, ComponentTypeKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return architectures.LoadArchitecture(key.ArchitectureId)
            ?? throw new KeyNotFoundException(
                $"Architecture '{key.ArchitectureId}' for component type '{key}' was not found.");
    }
}

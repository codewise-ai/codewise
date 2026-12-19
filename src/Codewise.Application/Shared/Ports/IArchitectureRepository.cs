namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Loads and saves the standalone software architectures. An architecture owns the
/// structure (layers, component types, capability types) and is referenced by modules.
/// </summary>
public interface IArchitectureRepository
{
    /// <summary>Loads every architecture. Each call returns fresh instances.</summary>
    IReadOnlyList<Architecture> Load();

    /// <summary>Loads one architecture, or throws when it does not exist.</summary>
    Architecture LoadArchitecture(string architectureId);

    /// <summary>True when an architecture with that id exists.</summary>
    bool Exists(string architectureId);

    /// <summary>Creates or replaces one architecture.</summary>
    void Save(Architecture architecture);

    /// <summary>Replaces the whole catalog. Used when creating or seeding a workspace.</summary>
    void SaveAll(IReadOnlyList<Architecture> architectures);
}

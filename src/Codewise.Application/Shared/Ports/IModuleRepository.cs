namespace Codewise.Application.Shared.Ports;

/// <summary>Loads and saves the architecture modules.</summary>
public interface IModuleRepository
{
    /// <summary>
    /// Loads and validates every module for a write workflow. Each call returns fresh
    /// instances so callers can mutate and save without leaking state.
    /// </summary>
    IReadOnlyList<Module> Load();

    /// <summary>
    /// Reads every module without re-applying write invariants. Read models use this so they
    /// can still report on a model that a write workflow would reject.
    /// </summary>
    IReadOnlyList<Module> Read();

    /// <summary>Loads and validates one module for a write workflow.</summary>
    Module LoadModule(string moduleId);

    /// <summary>Saves one module, keeping the other modules and validating the whole model.</summary>
    void Save(Module module);

    /// <summary>Replaces the whole model. Used when creating or seeding a workspace.</summary>
    void SaveAll(IReadOnlyList<Module> modules);
}

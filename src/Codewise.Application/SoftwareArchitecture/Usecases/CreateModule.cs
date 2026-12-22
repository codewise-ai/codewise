namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateModuleRequest(
    string ModuleId,
    string Name,
    string? ArchitectureId = null,
    string? RootPath = null);

public sealed record ModuleCreationResult(
    string ModuleId,
    string Name,
    string ArchitectureId,
    string RootPath);

/// <summary>
/// Creates a module with its basic identity and the architecture it is built on. When no
/// architecture is given, a module gets its own architecture with the same id, so a module
/// can start standalone and later point at a shared architecture.
/// </summary>
public sealed class CreateModule(IModuleRepository modules, IArchitectureRepository? architectures = null)
{
    public ModuleCreationResult Execute(CreateModuleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var existing = modules.Load();
        if (existing.Any(item => string.Equals(item.Id, request.ModuleId, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"Module '{request.ModuleId}' already exists.");
        }

        var architectureId = string.IsNullOrWhiteSpace(request.ArchitectureId)
            ? request.ModuleId
            : request.ArchitectureId;
        var architectureExists = architectures?.Exists(architectureId) ?? false;
        var architecture = architectureExists
            ? architectures!.LoadArchitecture(architectureId)
            : new Architecture(architectureId, architectureId == request.ModuleId ? request.Name : architectureId);

        var module = new Module(
            request.ModuleId,
            request.Name,
            architecture,
            ModuleRootPath.Create(request.RootPath));
        if (!architectureExists)
        {
            architectures?.Save(architecture);
        }

        modules.SaveAll([.. existing, module]);
        return new ModuleCreationResult(
            module.Id, module.Name, module.ArchitectureId, module.RootPath.Value);
    }
}

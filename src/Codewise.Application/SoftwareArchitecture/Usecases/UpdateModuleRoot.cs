using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateModuleRootRequest(string ModuleId, string? RootPath);

public sealed record ModuleRootResult(string ModuleId, string RootPath);

/// <summary>
/// Changes the workspace-relative folder a module's architecture paths start at. The root
/// is normalized and validated; it is stored on the module, never on the architecture.
/// </summary>
public sealed class UpdateModuleRoot(IModuleRepository modules)
{
    public ModuleRootResult Execute(UpdateModuleRootRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ModuleId);

        var module = modules.LoadModule(request.ModuleId);
        module.SetRootPath(request.RootPath);
        modules.Save(module);
        return new ModuleRootResult(module.Id, module.RootPath.Value);
    }
}

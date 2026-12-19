namespace Codewise.Application.SystemDesign.Usecases;

public sealed record UnbindBoundaryRequest(string ModuleId, string BindingId);

/// <summary>Removes a module-local boundary binding that no component uses.</summary>
public sealed class UnbindBoundary(IModuleRepository modules)
{
    public void Execute(UnbindBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var module = modules.LoadModule(request.ModuleId);
        module.RemoveBoundaryBinding(request.BindingId);
        modules.Save(module);
    }
}

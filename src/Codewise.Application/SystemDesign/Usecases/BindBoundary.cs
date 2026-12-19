namespace Codewise.Application.SystemDesign.Usecases;

public sealed record BindBoundaryRequest(
    string ModuleId,
    string BindingId,
    string Name,
    string TargetBoundaryId);

/// <summary>
/// Binds a workspace boundary into a module under a local id and name. A module can bind each
/// workspace boundary once; the local binding is what its components reference.
/// </summary>
public sealed class BindBoundary(IModuleRepository modules, IBoundaryCatalogRepository boundaries)
{
    public BoundaryBindingDetails Execute(BindBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var catalog = boundaries.Load();
        _ = catalog.Find(request.TargetBoundaryId);
        var module = modules.LoadModule(request.ModuleId);
        module.AddBoundaryBinding(request.BindingId, request.Name, request.TargetBoundaryId);
        modules.Save(module);
        return BoundaryBindingDetailsMapper.ToDetails(
            module.Id, module.FindBoundaryBinding(request.BindingId));
    }
}

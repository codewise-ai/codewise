using Codewise.Application.Shared.Ports;
using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.SystemDesign.Usecases;

public sealed record UpdateBoundaryBindingRequest(
    string ModuleId,
    string BindingId,
    string NewBindingId,
    string Name,
    string TargetBoundaryId);

/// <summary>
/// Renames a module-local boundary binding (id and/or name) and moves the components that
/// referenced the old id. The specification sidecar follows the identity change.
/// </summary>
public sealed class UpdateBoundaryBinding(
    IModuleRepository modules,
    IBoundaryCatalogRepository boundaries,
    IModelItemSpecificationStore specifications)
{
    public BoundaryBindingDetails Execute(UpdateBoundaryBindingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var newBindingId = string.IsNullOrWhiteSpace(request.NewBindingId)
            ? request.BindingId
            : request.NewBindingId;

        var catalog = boundaries.Load();
        _ = catalog.Find(request.TargetBoundaryId);
        var module = modules.LoadModule(request.ModuleId);
        module.UpdateBoundaryBinding(
            request.BindingId, newBindingId, request.Name, request.TargetBoundaryId);
        modules.Save(module);
        MoveSpecification(request.ModuleId, request.BindingId, newBindingId);
        return BoundaryBindingDetailsMapper.ToDetails(
            module.Id, module.FindBoundaryBinding(newBindingId));
    }

    /// <summary>
    /// The specification sidecar is addressed by model identity, so a renamed binding would
    /// otherwise leave its documentation behind at the old key.
    /// </summary>
    private void MoveSpecification(string moduleId, string oldBindingId, string newBindingId)
    {
        if (string.Equals(oldBindingId, newBindingId, StringComparison.Ordinal))
        {
            return;
        }

        var oldKey = BoundaryBindingKey.Create(moduleId, oldBindingId).ToStorageKey();
        if (!specifications.Exists(oldKey))
        {
            return;
        }

        var newKey = BoundaryBindingKey.Create(moduleId, newBindingId).ToStorageKey();
        var asset = specifications.Read(oldKey);
        if (!specifications.Exists(newKey))
        {
            specifications.Create(newKey, asset.Content);
        }

        specifications.Delete(oldKey);
    }
}

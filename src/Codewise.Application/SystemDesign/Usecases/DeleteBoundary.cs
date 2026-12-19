namespace Codewise.Application.SystemDesign.Usecases;

/// <summary>
/// Removes a boundary with no children, no dependents, and no module binding pointing at it.
/// Standard boundaries are reserved and can never be removed.
/// </summary>
public sealed class DeleteBoundary(IBoundaryCatalogRepository boundaries, IModuleRepository modules)
{
    public void Execute(string boundaryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(boundaryId);

        var binding = modules.Read()
            .SelectMany(module => module.BoundaryBindings)
            .FirstOrDefault(item => item.TargetBoundaryId == boundaryId);
        if (binding is not null)
        {
            throw new InvalidOperationException(
                $"Boundary '{boundaryId}' is bound in a module and cannot be removed.");
        }

        var catalog = boundaries.Load();
        catalog.Remove(boundaryId);
        boundaries.Save(catalog);
    }
}

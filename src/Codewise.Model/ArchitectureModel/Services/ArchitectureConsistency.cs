using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Commit-time checks for invariants that span aggregates. The architecture aggregate owns
/// components; the boundary catalog owns boundaries. A component references a boundary by id,
/// so the "boundary exists" rule can only be checked with both aggregates in view. Run these
/// checks at every load and save, and reuse them for draft validation.
/// </summary>
public static class ArchitectureConsistency
{
    public static void Validate(IReadOnlyList<Module> modules, BoundaryCatalogModel boundaries)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(boundaries);
        boundaries.Validate();
        foreach (var module in modules)
        {
            module.Validate();
        }

        EnsureBoundaryTargets(modules, boundaries);
        EnsureDistinctSourcePaths(modules);
    }

    /// <summary>Every module binding must point at a boundary that exists in the workspace catalog.</summary>
    private static void EnsureBoundaryTargets(
        IReadOnlyList<Module> modules,
        BoundaryCatalogModel boundaries)
    {
        foreach (var module in modules)
        {
            foreach (var binding in module.BoundaryBindings)
            {
                if (!boundaries.Boundaries.Any(boundary => boundary.Id == binding.TargetBoundaryId))
                {
                    throw new KeyNotFoundException(
                        $"Boundary binding '{binding.Id}' in module '{module.Id}' targets "
                        + $"boundary '{binding.TargetBoundaryId}', which was not found in the catalog.");
                }
            }
        }
    }

    /// <summary>One source path belongs to at most one component, across every module.</summary>
    private static void EnsureDistinctSourcePaths(IReadOnlyList<Module> modules)
    {
        var sourcePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var component in modules
            .SelectMany(module => module.Layers)
            .SelectMany(layer => layer.ComponentTypes)
            .SelectMany(type => type.Components))
        {
            if (component.SourceFile is not null && !sourcePaths.Add(component.SourceFile.RelativePath))
            {
                throw new InvalidOperationException(
                    $"Source path '{component.SourceFile.RelativePath}' is already registered to another component.");
            }
        }
    }
}

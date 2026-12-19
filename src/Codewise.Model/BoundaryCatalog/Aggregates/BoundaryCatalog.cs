namespace Codewise.Model.BoundaryCatalog;

/// <summary>
/// The workspace-level catalog of architectural boundaries. A boundary is an ownership area
/// with a dependency contract; it is independent of the module that implements it. Modules
/// bind boundaries locally (with their own id and name) and their components reference the
/// local binding. The catalog owns every boundary invariant and the workspace-wide dependency
/// graph.
///
/// <see cref="BoundaryIds.Shared"/> and <see cref="BoundaryIds.Composition"/> are always
/// present. They are reserved: users cannot add, rename, remove, re-parent, or declare
/// dependencies on them.
/// </summary>
public sealed class BoundaryCatalog
{
    private readonly List<Boundary> _boundaries = [];

    public BoundaryCatalog()
    {
        _boundaries.Add(new Boundary(BoundaryIds.Shared, BoundaryIds.SharedName));
        _boundaries.Add(new Boundary(BoundaryIds.Composition, BoundaryIds.CompositionName));
    }

    public IReadOnlyList<Boundary> Boundaries => _boundaries;

    public Boundary Find(string boundaryId) =>
        _boundaries.SingleOrDefault(item => item.Id == boundaryId)
        ?? throw new KeyNotFoundException($"Boundary '{boundaryId}' was not found.");

    public Boundary Add(Boundary boundary)
    {
        ArgumentNullException.ThrowIfNull(boundary);
        EnsureNotReserved(boundary.Id, "created");
        if (_boundaries.Any(item => item.Id == boundary.Id))
        {
            throw new InvalidOperationException($"Boundary '{boundary.Id}' already exists.");
        }

        ValidateParent(boundary.Id, boundary.ParentBoundaryId);
        _boundaries.Add(boundary);
        return boundary;
    }

    public void Update(
        string boundaryId,
        string name,
        IReadOnlyList<string> dependencies,
        string? parentBoundaryId = null)
    {
        var boundary = Find(boundaryId);
        EnsureNotReserved(boundaryId, "updated");
        ValidateDependencies(boundaryId, dependencies);
        ValidateParent(boundaryId, parentBoundaryId);
        boundary.Update(name, dependencies, parentBoundaryId);
    }

    /// <summary>
    /// Returns the boundaries a boundary depends on after applying the architectural rules:
    /// Shared is implicit for every regular boundary, Composition depends on every other
    /// boundary, and Shared depends on nothing.
    /// </summary>
    public IReadOnlyList<Boundary> EffectiveDependencies(string boundaryId)
    {
        var boundary = Find(boundaryId);
        if (boundaryId == BoundaryIds.Shared)
        {
            return [];
        }

        if (boundaryId == BoundaryIds.Composition)
        {
            return _boundaries.Where(item => item.Id != boundary.Id).ToArray();
        }

        var dependencies = new List<Boundary> { Find(BoundaryIds.Shared) };
        dependencies.AddRange(boundary.Dependencies.Select(Find));
        return dependencies;
    }

    /// <summary>Removes a boundary with no children and no dependents.</summary>
    public void Remove(string boundaryId)
    {
        var boundary = Find(boundaryId);
        EnsureNotReserved(boundaryId, "removed");
        if (_boundaries.Any(item => item.ParentBoundaryId == boundaryId))
        {
            throw new InvalidOperationException(
                $"Boundary '{boundaryId}' has children and cannot be removed.");
        }

        if (_boundaries.Any(item => item.Dependencies.Contains(boundaryId, StringComparer.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Boundary '{boundaryId}' is a dependency of another boundary and cannot be removed.");
        }

        _boundaries.Remove(boundary);
    }

    public void Validate()
    {
        if (_boundaries.Select(boundary => boundary.Id).Distinct(StringComparer.Ordinal).Count()
            != _boundaries.Count)
        {
            throw new InvalidOperationException("Boundary ids are not unique in the catalog.");
        }

        foreach (var reservedId in new[] { BoundaryIds.Shared, BoundaryIds.Composition })
        {
            if (!_boundaries.Any(boundary => boundary.Id == reservedId))
            {
                throw new InvalidOperationException(
                    $"Boundary catalog must contain the reserved '{reservedId}' boundary.");
            }
        }

        foreach (var boundary in _boundaries)
        {
            if (BoundaryIds.IsReserved(boundary.Id))
            {
                if (boundary.ParentBoundaryId is not null)
                {
                    throw new InvalidOperationException(
                        $"Reserved boundary '{boundary.Id}' cannot have a parent boundary.");
                }

                if (boundary.Dependencies.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"Reserved boundary '{boundary.Id}' cannot declare dependencies.");
                }

                continue;
            }

            ValidateParent(boundary.Id, boundary.ParentBoundaryId);
            ValidateDependencies(boundary.Id, boundary.Dependencies);
        }
    }

    private void ValidateParent(string boundaryId, string? parentBoundaryId)
    {
        if (string.IsNullOrWhiteSpace(parentBoundaryId))
        {
            return;
        }

        if (BoundaryIds.IsReserved(boundaryId))
        {
            throw new InvalidOperationException(
                $"Reserved boundary '{boundaryId}' cannot have a parent boundary.");
        }

        if (parentBoundaryId == boundaryId)
        {
            throw new InvalidOperationException($"Boundary '{boundaryId}' cannot be its own parent.");
        }

        if (BoundaryIds.IsReserved(parentBoundaryId))
        {
            throw new InvalidOperationException(
                $"Boundary '{boundaryId}' cannot have reserved boundary '{parentBoundaryId}' as its parent.");
        }

        var parent = Find(parentBoundaryId);
        var current = parent.ParentBoundaryId;
        while (current is not null)
        {
            if (current == boundaryId)
            {
                throw new InvalidOperationException(
                    $"Boundary hierarchy for '{boundaryId}' contains a cycle.");
            }

            current = Find(current).ParentBoundaryId;
        }
    }

    private void ValidateDependencies(string boundaryId, IReadOnlyList<string> dependencies)
    {
        if (BoundaryIds.IsReserved(boundaryId))
        {
            if (dependencies.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Reserved boundary '{boundaryId}' cannot declare dependencies.");
            }

            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependencyId in dependencies)
        {
            if (string.IsNullOrWhiteSpace(dependencyId))
            {
                throw new ArgumentException("A boundary dependency id cannot be empty.", nameof(dependencies));
            }

            if (dependencyId == boundaryId)
            {
                throw new InvalidOperationException($"Boundary '{boundaryId}' cannot depend on itself.");
            }

            if (!seen.Add(dependencyId))
            {
                throw new InvalidOperationException(
                    $"Boundary '{boundaryId}' declares dependency '{dependencyId}' more than once.");
            }

            _ = Find(dependencyId);
            if (dependencyId == BoundaryIds.Shared)
            {
                throw new InvalidOperationException(
                    $"Boundary '{boundaryId}' cannot declare Shared boundary '{dependencyId}'; Shared is implicit.");
            }

            if (dependencyId == BoundaryIds.Composition)
            {
                throw new InvalidOperationException(
                    $"Boundary '{boundaryId}' cannot depend on Composition boundary '{dependencyId}'.");
            }
        }

        EnsureNoDependencyCycle(boundaryId, dependencies);
    }

    private void EnsureNoDependencyCycle(string boundaryId, IReadOnlyList<string> dependencies)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(dependencies);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current == boundaryId)
            {
                throw new InvalidOperationException(
                    $"Boundary dependencies for '{boundaryId}' contain a cycle.");
            }

            if (!visited.Add(current))
            {
                continue;
            }

            foreach (var next in Find(current).Dependencies)
            {
                pending.Push(next);
            }
        }
    }

    private static void EnsureNotReserved(string boundaryId, string action)
    {
        if (BoundaryIds.IsReserved(boundaryId))
        {
            throw new InvalidOperationException(
                $"Reserved boundary '{boundaryId}' cannot be {action}.");
        }
    }
}

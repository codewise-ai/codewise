using Codewise.Model.BoundaryCatalog;
using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;

namespace Codewise.Infrastructure.BoundaryCatalog;

/// <summary>
/// The persisted, versioned representation of the product-level boundary catalog. It is a
/// storage contract only: it mirrors the aggregate shape without carrying domain behavior.
/// </summary>
public sealed class BoundaryCatalogDocument
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; init; }
    public List<BoundaryDocument> Boundaries { get; init; } = [];

    public BoundaryCatalogModel ToDomain()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported boundary catalog schema version {SchemaVersion}; "
                + $"expected {CurrentSchemaVersion}.");
        }

        var catalog = new BoundaryCatalogModel();
        foreach (var boundaryDocument in OrderBoundaryDocuments(
                     Boundaries.Where(item => !BoundaryIds.IsReserved(item.Id)).ToArray()))
        {
            catalog.Add(boundaryDocument.ToDomain());
        }

        return catalog;
    }

    public static BoundaryCatalogDocument FromDomain(BoundaryCatalogModel catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return new BoundaryCatalogDocument
        {
            SchemaVersion = CurrentSchemaVersion,
            Boundaries = catalog.Boundaries
                .Where(boundary => !BoundaryIds.IsReserved(boundary.Id))
                .Select(BoundaryDocument.FromDomain)
                .ToList()
        };
    }

    /// <summary>
    /// Orders boundaries so a parent always appears before its children, which the aggregate
    /// requires when re-attaching boundaries to a fresh catalog.
    /// </summary>
    private static IReadOnlyList<BoundaryDocument> OrderBoundaryDocuments(
        IReadOnlyList<BoundaryDocument> boundaries)
    {
        var ordered = new List<BoundaryDocument>(boundaries.Count);
        var pending = boundaries.ToList();
        while (pending.Count > 0)
        {
            var added = false;
            for (var index = pending.Count - 1; index >= 0; index--)
            {
                var candidate = pending[index];
                if (candidate.ParentBoundaryId is null
                    || ordered.Any(item => item.Id == candidate.ParentBoundaryId))
                {
                    ordered.Add(candidate);
                    pending.RemoveAt(index);
                    added = true;
                }
            }

            if (!added)
            {
                break;
            }
        }

        ordered.AddRange(pending);
        return ordered;
    }
}

using Codewise.Model.BoundaryCatalog;

namespace Codewise.Application.Shared.Ports;

/// <summary>Loads and saves the product-level boundary catalog.</summary>
public interface IBoundaryCatalogRepository
{
    /// <summary>
    /// Loads and validates the catalog for a write workflow. Each call returns a fresh
    /// instance so callers can mutate and save without leaking state.
    /// </summary>
    BoundaryCatalog Load();

    /// <summary>
    /// Reads the catalog without re-applying write invariants. Read models use this so they
    /// can still report on a catalog that a write workflow would reject.
    /// </summary>
    BoundaryCatalog Read();

    /// <summary>Replaces the whole catalog after validating it.</summary>
    void Save(BoundaryCatalog catalog);
}

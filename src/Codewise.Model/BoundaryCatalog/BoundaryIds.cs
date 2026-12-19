namespace Codewise.Model.BoundaryCatalog;

/// <summary>
/// The two conceptual boundaries every workspace owns implicitly. Their ids are reserved and
/// fixed: users never create, rename, remove, or re-parent them.
/// </summary>
public static class BoundaryIds
{
    public const string Shared = "shared";
    public const string Composition = "composition";

    public const string SharedName = "Shared";
    public const string CompositionName = "Composition";

    public static bool IsReserved(string boundaryId) =>
        boundaryId is Shared or Composition;
}

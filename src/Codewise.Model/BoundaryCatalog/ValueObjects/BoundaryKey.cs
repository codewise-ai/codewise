using Codewise.Model.Shared;

namespace Codewise.Model.BoundaryCatalog;

/// <summary>Identity of a product-level boundary.</summary>
public sealed record BoundaryKey
{
    private BoundaryKey(string boundaryId)
    {
        BoundaryId = IdentifierSegment.Create(boundaryId, nameof(boundaryId)).Value;
    }

    public string BoundaryId { get; }

    public static BoundaryKey Create(string boundaryId) => new(boundaryId);

    public string ToStorageKey() => $"@BOUNDARIES/{BoundaryId}";
}

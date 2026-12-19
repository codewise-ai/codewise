using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// One component contribution of a planned capability. The recipe only declares intent:
/// identifiers, placement and stored placeholder-value references, never source content.
/// </summary>
public sealed record RecipeComponent
{
    private readonly List<PlaceholderValue> _placeholderValues;

    public RecipeComponent(
        string componentId,
        RecipeAction action,
        string boundaryId,
        string? slotId = null,
        string? layerId = null,
        string? componentTypeId = null,
        string? name = null,
        IReadOnlyList<PlaceholderValue>? placeholderValues = null)
    {
        ComponentId = IdentifierSegment.Create(componentId, nameof(componentId)).Value;
        Action = action;
        BoundaryId = IdentifierSegment.Create(boundaryId, nameof(boundaryId)).Value;
        SlotId = Normalize(slotId, nameof(slotId));
        LayerId = Normalize(layerId, nameof(layerId));
        ComponentTypeId = Normalize(componentTypeId, nameof(componentTypeId));
        if (SlotId is null && LayerId is null)
        {
            throw new InvalidOperationException(
                $"Recipe component '{ComponentId}' must declare slotId or layerId.");
        }

        Name = string.IsNullOrWhiteSpace(name) ? ComponentId : name.Trim();
        _placeholderValues = (placeholderValues ?? []).ToList();
        if (_placeholderValues.Select(value => value.Id).Distinct(StringComparer.Ordinal).Count()
            != _placeholderValues.Count)
        {
            throw new InvalidOperationException(
                $"Recipe component '{ComponentId}' declares the same placeholder value more than once.");
        }

        foreach (var value in _placeholderValues)
        {
            _ = IdentifierSegment.Create(value.Id, nameof(placeholderValues));
            if (string.IsNullOrWhiteSpace(value.Sha256))
            {
                throw new InvalidOperationException(
                    $"Recipe component '{ComponentId}' placeholder '{value.Id}' has no hash.");
            }
        }
    }

    public string ComponentId { get; }
    public string Name { get; }
    public RecipeAction Action { get; }
    public string BoundaryId { get; }
    public string? SlotId { get; }
    public string? LayerId { get; }
    public string? ComponentTypeId { get; }
    public IReadOnlyList<PlaceholderValue> PlaceholderValues => _placeholderValues;

    /// <summary>Placement discriminator used by the placeholder store and identity keys.</summary>
    public string Placement =>
        SlotId is not null ? $"slot-{SlotId}" : $"layer-{LayerId}";

    private static string? Normalize(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return IdentifierSegment.Create(value.Trim(), parameterName).Value;
    }
}

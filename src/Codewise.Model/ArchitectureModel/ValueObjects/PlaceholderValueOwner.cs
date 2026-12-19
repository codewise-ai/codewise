using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Identity of the model item that owns a stored placeholder value. The owner is a closed
/// set of shapes so every kind carries only its required identity segments and no invalid
/// combination (for example a slot without a capability type) can be constructed.
/// </summary>
public abstract record PlaceholderValueOwner
{
    private PlaceholderValueOwner()
    {
    }

    public sealed record ComponentOwner(
        ComponentKey Component,
        ComponentTypeKey ComponentType) : PlaceholderValueOwner;

    public sealed record CapabilitySlotOwner : PlaceholderValueOwner
    {
        public CapabilitySlotOwner(string architectureId, string capabilityTypeId, string slotId)
        {
            ArchitectureId = IdentifierSegment.Create(architectureId, nameof(architectureId)).Value;
            CapabilityTypeId = IdentifierSegment.Create(capabilityTypeId, nameof(capabilityTypeId)).Value;
            SlotId = IdentifierSegment.Create(slotId, nameof(slotId)).Value;
        }

        public string ArchitectureId { get; }
        public string CapabilityTypeId { get; }
        public string SlotId { get; }
    }

    public sealed record RecipeComponentOwner : PlaceholderValueOwner
    {
        public RecipeComponentOwner(
            string recipeId,
            string moduleId,
            string boundaryId,
            string componentId,
            string? slotId,
            string? layerId)
        {
            RecipeId = IdentifierSegment.Create(recipeId, nameof(recipeId)).Value;
            ModuleId = IdentifierSegment.Create(moduleId, nameof(moduleId)).Value;
            BoundaryId = IdentifierSegment.Create(boundaryId, nameof(boundaryId)).Value;
            ComponentId = IdentifierSegment.Create(componentId, nameof(componentId)).Value;
            SlotId = Normalize(slotId);
            LayerId = Normalize(layerId);
            if (SlotId is null && LayerId is null)
            {
                throw new ArgumentException(
                    "A recipe placeholder-value owner requires a slot id or a layer id.",
                    nameof(slotId));
            }
        }

        public string RecipeId { get; }
        public string ModuleId { get; }
        public string BoundaryId { get; }
        public string ComponentId { get; }
        public string? SlotId { get; }
        public string? LayerId { get; }

        public string Placement => SlotId is not null ? $"slot-{SlotId}" : $"layer-{LayerId}";

        private static string? Normalize(string? value) =>
            string.IsNullOrWhiteSpace(value)
                ? null
                : IdentifierSegment.Create(value.Trim(), nameof(value)).Value;
    }
}

using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// One planned capability inside a module. It mirrors the model capability shape
/// (id, name, capabilityTypeId, components) and adds the module and intended action.
/// </summary>
public sealed record RecipeCapability
{
    private readonly List<RecipeComponent> _components;

    public RecipeCapability(
        string module,
        RecipeAction action,
        string id,
        string capabilityTypeId,
        string? name = null,
        IReadOnlyList<RecipeComponent>? components = null)
    {
        Module = IdentifierSegment.Create(module, nameof(module)).Value;
        Action = action;
        Id = IdentifierSegment.Create(id, nameof(id)).Value;
        CapabilityTypeId = IdentifierSegment.Create(capabilityTypeId, nameof(capabilityTypeId)).Value;
        Name = string.IsNullOrWhiteSpace(name) ? Id : name.Trim();
        _components = (components ?? []).ToList();
        if (_components.Select(component => component.ComponentId)
                .Distinct(StringComparer.Ordinal).Count() != _components.Count)
        {
            throw new InvalidOperationException(
                $"Recipe capability '{Module}/{CapabilityTypeId}/{Id}' declares the same component id more than once.");
        }
    }

    public string Module { get; }
    public RecipeAction Action { get; }
    public string Id { get; }
    public string Name { get; }
    public string CapabilityTypeId { get; }
    public IReadOnlyList<RecipeComponent> Components => _components;
}

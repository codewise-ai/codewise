using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A workspace-level plan of change (recipe), owned by the workspace rather than one
/// architecture. It declares capability and component intent across modules, keeps stored
/// placeholder-value references, and has a Markdown specification stored through the shared
/// specification mechanism. It never stores source content.
/// </summary>
public sealed class Recipe
{
    private readonly List<RecipeCapability> _capabilities;

    public Recipe(
        string id,
        RecipeState state,
        IReadOnlyList<RecipeCapability>? capabilities = null,
        string? name = null)
    {
        Id = IdentifierSegment.Create(id, nameof(id)).Value;
        State = state;
        Name = string.IsNullOrWhiteSpace(name) ? Id : name.Trim();
        _capabilities = (capabilities ?? []).ToList();
        if (_capabilities
                .Select(capability => (capability.Module, capability.CapabilityTypeId, capability.Id))
                .Distinct().Count() != _capabilities.Count)
        {
            throw new InvalidOperationException(
                $"Recipe '{Id}' declares the same capability more than once.");
        }
    }

    public string Id { get; }
    public string Name { get; }
    public RecipeState State { get; }
    public IReadOnlyList<RecipeCapability> Capabilities => _capabilities;

    public Recipe WithState(RecipeState state) =>
        new(Id, state, _capabilities, Name);

    public Recipe WithCapabilities(IReadOnlyList<RecipeCapability> capabilities) =>
        new(Id, State, capabilities, Name);

    public string SpecificationKey => RecipeKey.Create(Id).ToStorageKey();
}

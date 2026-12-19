using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

public sealed class Component(string id, string name, string boundaryBindingId, SourceFile? sourceFile)
    : DomainEntity(id, name)
{
    private readonly List<PlaceholderValue> _placeholderValues = [];

    public string BoundaryBindingId { get; private set; } = boundaryBindingId;
    public SourceFile? SourceFile { get; private set; } = sourceFile;
    public IReadOnlyList<PlaceholderValue> PlaceholderValues => _placeholderValues;

    internal void Update(string name, string boundaryBindingId, SourceFile sourceFile)
    {
        Rename(name);
        BoundaryBindingId = boundaryBindingId;
        SourceFile = sourceFile;
    }

    /// <summary>Points the component at another module-local binding id.</summary>
    internal void RebindBoundary(string boundaryBindingId) =>
        BoundaryBindingId = boundaryBindingId;

    public void SetPlaceholderValue(PlaceholderValue value)
    {
        _placeholderValues.RemoveAll(item => item.Id == value.Id);
        _placeholderValues.Add(value);
    }

    public void RemovePlaceholderValue(string id) =>
        _placeholderValues.RemoveAll(item => item.Id == id);
}

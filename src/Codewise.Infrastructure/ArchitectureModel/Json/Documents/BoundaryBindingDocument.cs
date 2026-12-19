namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class BoundaryBindingDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string TargetBoundaryId { get; init; } = string.Empty;
}

using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Decides whether a component type is complete. A type is usable only when it declares a
/// kind and has an effective path template. A content template is also required unless the
/// type opts out with <see cref="ComponentType.RequiresTemplate"/> set to false.
/// The caller supplies whether a content template exists and has content, because the
/// template itself is stored outside the aggregate.
/// </summary>
public static class ComponentTypeCompletionPolicy
{
    public static bool IsComplete(
        ComponentType componentType,
        IReadOnlyList<ComponentType> hierarchy,
        bool hasContentTemplate) =>
        !string.IsNullOrWhiteSpace(componentType.Kind)
        && !string.IsNullOrWhiteSpace(componentType.EffectiveFilePathTemplate(hierarchy))
        && (!componentType.RequiresTemplate || hasContentTemplate);
}

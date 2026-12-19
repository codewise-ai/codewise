
namespace Codewise.Application.SoftwareArchitecture.Contracts;

public sealed record ComponentTypeDetails(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string Name,
    string Kind,
    string? FilePathTemplate,
    string? BaseComponentTypeKey,
    IReadOnlyList<DeclaredPlaceholder> Placeholders,
    IReadOnlyList<DeclaredPlaceholder> EffectivePlaceholders,
    string? EffectiveFilePathTemplate,
    int ComponentCount,
    bool IsIncomplete,
    string? ContentTemplateInheritedFrom,
    string? FilePathTemplateInheritedFrom,
    bool RequiresTemplate,
    string Cardinality);

internal static class ComponentTypeDetailsMapper
{
    public static ComponentTypeDetails ToDetails(
        Architecture architecture,
        string layerId,
        ComponentType componentType,
        IComponentTypeTemplateStore specificationStorage)
    {
        var hierarchy = architecture.GetComponentTypeHierarchy(layerId, componentType.Id);
        return new(
            architecture.Id,
            layerId,
            componentType.Id,
            componentType.Name,
            componentType.Kind,
            componentType.FilePathTemplate,
            componentType.BaseComponentType?.ToString(),
            componentType.Placeholders
                .Select(PlaceholderDeclarationMapper.ToDeclaration)
                .ToArray(),
            componentType.EffectivePlaceholders(hierarchy)
                .Select(PlaceholderDeclarationMapper.ToDeclaration)
                .ToArray(),
            componentType.EffectiveFilePathTemplate(hierarchy),
            componentType.Components.Count,
            componentType.IsIncomplete,
            FindContentTemplateInheritedFrom(architecture, hierarchy, specificationStorage),
            string.IsNullOrWhiteSpace(componentType.FilePathTemplate)
                ? hierarchy
                    .Skip(1)
                    .FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate.FilePathTemplate))
                    ?.Id
                : null,
            componentType.RequiresTemplate,
            componentType.EffectiveCardinality(hierarchy).ToWire());
    }

    /// <summary>
    /// Returns the id of the ancestor that supplies the content template, or null when the
    /// template belongs to this type or does not exist at all. The value is derived from the
    /// inheritance chain and storage, never persisted.
    /// </summary>
    private static string? FindContentTemplateInheritedFrom(
        Architecture architecture,
        IReadOnlyList<ComponentType> hierarchy,
        IComponentTypeTemplateStore specificationStorage)
    {
        for (var index = 0; index < hierarchy.Count; index++)
        {
            var key = architecture.GetComponentTypeKey(hierarchy[index]);
            if (specificationStorage.ComponentTypeTemplateExists(key))
            {
                return index == 0 ? null : hierarchy[index].Id;
            }
        }

        return null;
    }
}


namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record GetComponentTypeContextRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId);

public sealed record ComponentTypeContext(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string ModuleName,
    string LayerName,
    string ComponentTypeName,
    string ComponentTypeKind,
    string? FilePathTemplate,
    IReadOnlyList<DeclaredPlaceholder> Placeholders,
    SpecificationAsset? ContentTemplate,
    bool IsIncomplete,
    bool RequiresTemplate,
    string Cardinality);

/// <summary>
/// Reads one component type's effective metadata, placeholders, path template, and content
/// template. Inheritance rules stay in the aggregate; the template file is resolved by identity.
/// </summary>
public sealed class GetComponentTypeContext(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specifications)
{
    public ComponentTypeContext Execute(GetComponentTypeContextRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var layer = architecture.FindLayer(request.LayerId);
        var hierarchy = architecture.GetComponentTypeHierarchy(
            request.LayerId, request.ComponentTypeId);
        var componentType = hierarchy[0];
        return new ComponentTypeContext(
            request.ArchitectureId,
            request.LayerId,
            request.ComponentTypeId,
            architecture.Name,
            layer.Name,
            componentType.Name,
            componentType.Kind,
            componentType.EffectiveFilePathTemplate(hierarchy),
            componentType.EffectivePlaceholders(hierarchy)
                .Select(PlaceholderDeclarationMapper.ToDeclaration)
                .ToArray(),
            ReadContentTemplate(architecture, hierarchy),
            componentType.IsIncomplete,
            componentType.RequiresTemplate,
            componentType.EffectiveCardinality(hierarchy).ToWire());
    }

    private SpecificationAsset? ReadContentTemplate(
        Architecture architecture,
        IReadOnlyList<ComponentType> hierarchy) =>
        specifications.FindComponentTypeTemplate(
            hierarchy.Select(architecture.GetComponentTypeKey).ToArray());
}


namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateComponentTypeRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string Name,
    string? Kind,
    string? BaseComponentTypeKey = null,
    IReadOnlyList<DeclaredPlaceholder>? Placeholders = null,
    bool? RequiresTemplate = null,
    string? Cardinality = null);

/// <summary>
/// Updates an existing component type. Domain rules stay in the aggregate; this use case only
/// translates between the aggregate and the contract.
/// </summary>
public sealed class UpdateComponentType(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specificationStorage)
{
    public ComponentTypeDetails Execute(UpdateComponentTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var current = architecture.FindComponentType(request.LayerId, request.ComponentTypeId);
        architecture.UpdateComponentType(
            request.LayerId,
            request.ComponentTypeId,
            request.Name,
            request.Kind,
            current.FilePathTemplate,
            request.BaseComponentTypeKey,
            PlaceholderDeclarationMapper.FromDeclarations(request.Placeholders),
            request.RequiresTemplate ?? current.RequiresTemplate,
            request.Cardinality is null
                ? current.DeclaredCardinality
                : ComponentCardinalities.ParseOrMany(request.Cardinality, nameof(request.Cardinality)));
        architecture.SetComponentTypeIncomplete(
            request.LayerId,
            request.ComponentTypeId,
            !ComponentTypeCompletionEvaluator.Evaluate(
                architecture,
                request.LayerId,
                request.ComponentTypeId,
                specificationStorage));
        architectures.Save(architecture);

        var updated = architecture.FindComponentType(request.LayerId, request.ComponentTypeId);
        return ComponentTypeDetailsMapper.ToDetails(
            architecture, request.LayerId, updated, specificationStorage);
    }
}

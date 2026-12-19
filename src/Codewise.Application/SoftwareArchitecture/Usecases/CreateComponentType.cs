
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateComponentTypeRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string Name,
    string? Kind,
    string? FilePathTemplate = null,
    string? ContentTemplate = null,
    string? BaseComponentTypeKey = null,
    IReadOnlyList<DeclaredPlaceholder>? Placeholders = null,
    bool RequiresTemplate = false,
    string? Cardinality = null);

public sealed record ComponentTypeCreationResult(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string Name,
    string Kind,
    SpecificationAsset ContentTemplate,
    bool IsIncomplete);

/// <summary>
/// Creates a component type together with its content template, compensating the template
/// write if the model cannot be persisted. Rendering syntax is validated through a port.
/// </summary>
public sealed class CreateComponentType(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore specificationStorage,
    ITemplateValidator templateValidator)
{
    public ComponentTypeCreationResult Execute(CreateComponentTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var resolvedPathTemplate = request.FilePathTemplate
            ?? (string.IsNullOrWhiteSpace(request.BaseComponentTypeKey) ? "src/{{ componentId }}.cs" : null);
        var resolvedContentTemplate = request.ContentTemplate ?? string.Empty;
        if (resolvedPathTemplate is not null)
        {
            ValidateTemplate(resolvedPathTemplate, "filePathTemplate", "A path template cannot be empty.");
        }

        ValidateTemplate(resolvedContentTemplate, "contentTemplate", "");

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        architecture.AddComponentType(
            request.LayerId,
            request.ComponentTypeId,
            request.Name,
            request.Kind,
            resolvedPathTemplate,
            request.BaseComponentTypeKey,
            PlaceholderDeclarationMapper.FromDeclarations(request.Placeholders),
            request.RequiresTemplate,
            string.IsNullOrWhiteSpace(request.Cardinality)
                ? null
                : ComponentCardinalities.ParseOrMany(request.Cardinality, nameof(request.Cardinality)));

        var componentTypeKey = ComponentTypeKey.Create(
            request.ArchitectureId, request.LayerId, request.ComponentTypeId);
        SpecificationAsset contentAsset;
        var createdLocalTemplate = false;
        var inheritedTemplate = request.ContentTemplate is null
            ? FindInheritedTemplate(architecture, componentTypeKey)
            : null;
        if (inheritedTemplate is not null)
        {
            contentAsset = inheritedTemplate;
        }
        else
        {
            contentAsset = specificationStorage.CreateComponentTypeTemplate(
                componentTypeKey, resolvedContentTemplate);
            createdLocalTemplate = true;
        }

        var componentType = architecture.FindComponentType(request.LayerId, request.ComponentTypeId);
        architecture.SetComponentTypeIncomplete(
            request.LayerId,
            request.ComponentTypeId,
            !ComponentTypeCompletionEvaluator.Evaluate(
                architecture,
                request.LayerId,
                request.ComponentTypeId,
                specificationStorage));

        try
        {
            architectures.Save(architecture);
        }
        catch
        {
            if (createdLocalTemplate)
            {
                specificationStorage.DeleteComponentTypeTemplate(componentTypeKey);
            }

            throw;
        }

        return new ComponentTypeCreationResult(
            request.ArchitectureId,
            request.LayerId,
            request.ComponentTypeId,
            request.Name,
            componentType.Kind,
            contentAsset,
            componentType.IsIncomplete);
    }

    private SpecificationAsset? FindInheritedTemplate(
        Architecture architecture,
        ComponentTypeKey componentTypeKey)
    {
        var hierarchy = architecture.GetComponentTypeHierarchy(
            componentTypeKey.LayerId, componentTypeKey.ComponentTypeId);
        return specificationStorage.FindComponentTypeTemplate(
            hierarchy.Skip(1).Select(architecture.GetComponentTypeKey).ToArray());
    }

    private void ValidateTemplate(string content, string parameterName, string emptyMessage)
    {
        if (string.IsNullOrWhiteSpace(content) && emptyMessage.Length > 0)
        {
            throw new ArgumentException(emptyMessage, parameterName);
        }

        var errors = templateValidator.Validate(content);
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors), parameterName);
        }
    }
}

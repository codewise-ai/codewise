
namespace Codewise.Application.SoftwareArchitecture.Usecases;

/// <summary>
/// A component type is complete and usable once it has a kind and an effective path template,
/// plus a non-empty effective content template when it requires one. A new type is created
/// incomplete so its templates and metadata can be filled in from the view/update form.
/// </summary>
internal static class ComponentTypeCompletionEvaluator
{
    /// <summary>Convenience for callers that already hold a module.</summary>
    public static bool Evaluate(
        Module module,
        string layerId,
        string componentTypeId,
        IComponentTypeTemplateStore specifications) =>
        Evaluate(module.Architecture, layerId, componentTypeId, specifications);

    public static bool Evaluate(
        Architecture architecture,
        string layerId,
        string componentTypeId,
        IComponentTypeTemplateStore specifications)
    {
        var hierarchy = architecture.GetComponentTypeHierarchy(layerId, componentTypeId);
        var componentType = hierarchy[0];
        var hasContentTemplate = false;
        if (componentType.RequiresTemplate)
        {
            var found = false;
            foreach (var ancestor in hierarchy)
            {
                var key = architecture.GetComponentTypeKey(ancestor);
                if (!specifications.ComponentTypeTemplateExists(key))
                {
                    continue;
                }

                hasContentTemplate = !string.IsNullOrWhiteSpace(
                    specifications.ReadComponentTypeTemplate(key).Content);
                found = true;
                break;
            }

            if (!found)
            {
                return false;
            }
        }

        return ComponentTypeCompletionPolicy.IsComplete(
            componentType,
            hierarchy,
            hasContentTemplate);
    }
}

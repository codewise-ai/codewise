using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Identity of a component type across an architecture:
/// <c>architectureId/layerId/componentTypeId</c>.
/// Parsing and formatting live here so the rest of the domain never splits URI strings.
/// </summary>
public sealed record ComponentTypeKey
{
    private ComponentTypeKey(string architectureId, string layerId, string componentTypeId)
    {
        ArchitectureId = IdentifierSegment.Create(architectureId, nameof(architectureId)).Value;
        LayerId = IdentifierSegment.Create(layerId, nameof(layerId)).Value;
        ComponentTypeId = IdentifierSegment.Create(componentTypeId, nameof(componentTypeId)).Value;
    }

    public string ArchitectureId { get; }
    public string LayerId { get; }
    public string ComponentTypeId { get; }

    public static ComponentTypeKey Create(string architectureId, string layerId, string componentTypeId) =>
        new(architectureId, layerId, componentTypeId);

    public static bool TryParse(string? value, out ComponentTypeKey? componentTypeUri)
    {
        componentTypeUri = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var segments = value.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 3
            || !IdentifierSegment.TryCreate(segments[0], out _)
            || !IdentifierSegment.TryCreate(segments[1], out _)
            || !IdentifierSegment.TryCreate(segments[2], out _))
        {
            return false;
        }

        componentTypeUri = new ComponentTypeKey(segments[0], segments[1], segments[2]);
        return true;
    }

    public static ComponentTypeKey Parse(string value, string parameterName)
    {
        if (!TryParse(value, out var componentTypeUri))
        {
            throw new ArgumentException(
                "Base component type URI must be 'architectureId/layerId/componentTypeId'.", parameterName);
        }

        return componentTypeUri!;
    }

    /// <summary>
    /// The storage key keeps its historic <c>@MODULES/</c> prefix so existing specifications
    /// and templates stay addressable; the first segment is the architecture id.
    /// </summary>
    public string ToStorageKey() =>
        $"@MODULES/{ArchitectureId}/@LAYERS/{LayerId}/@COMPONENTTYPES/{ComponentTypeId}";

    public override string ToString() => $"{ArchitectureId}/{LayerId}/{ComponentTypeId}";
}

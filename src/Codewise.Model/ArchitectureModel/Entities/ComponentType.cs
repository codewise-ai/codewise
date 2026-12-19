using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

public sealed class ComponentType(
    string id,
    string name,
    string kind,
    string? filePathTemplate = null,
    ComponentTypeKey? baseComponentType = null,
    bool isIncomplete = false,
    bool requiresTemplate = false,
    ComponentCardinality? cardinality = null) : DomainEntity(id, name)
{
    private readonly List<ComponentPlaceholder> _placeholders = [];
    private readonly List<Component> _components = [];

    public string Kind { get; private set; } = kind;
    public string? FilePathTemplate { get; private set; } = filePathTemplate;
    public ComponentTypeKey? BaseComponentType { get; private set; } = baseComponentType;
    public bool IsIncomplete { get; private set; } = isIncomplete;
    public bool RequiresTemplate { get; private set; } = requiresTemplate;

    /// <summary>The declared cardinality, or null when the type inherits it from its base type.</summary>
    public ComponentCardinality? DeclaredCardinality { get; private set; } = cardinality;
    public IReadOnlyList<ComponentPlaceholder> Placeholders => _placeholders;
    public IReadOnlyList<Component> Components => _components;

    private const int MaxPlaceholderFieldDepth = 8;

    public Component FindComponent(string componentId) =>
        _components.SingleOrDefault(item => item.Id == componentId)
        ?? throw new KeyNotFoundException(
            $"Component in component type '{Id}' '{componentId}' was not found.");

    public IReadOnlyList<ComponentPlaceholder> EffectivePlaceholders(IReadOnlyList<ComponentType> hierarchy) =>
        hierarchy.Reverse()
            .SelectMany(type => type.Placeholders)
            .GroupBy(placeholder => placeholder.Id, StringComparer.Ordinal)
            .Select(group => group.Last())
            .ToArray();

    public string? EffectiveFilePathTemplate(IReadOnlyList<ComponentType> hierarchy) =>
        hierarchy.Select(type => type.FilePathTemplate)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    /// <summary>The nearest declared cardinality on the type or its base chain; Many when none.</summary>
    public ComponentCardinality EffectiveCardinality(IReadOnlyList<ComponentType> hierarchy) =>
        hierarchy.Select(type => type.DeclaredCardinality)
            .FirstOrDefault(value => value.HasValue) ?? ComponentCardinality.Many;

    internal void SetCardinality(ComponentCardinality? cardinality) => DeclaredCardinality = cardinality;

    internal void SetIncomplete(bool isIncomplete) => IsIncomplete = isIncomplete;

    internal void SetRequiresTemplate(bool requiresTemplate) => RequiresTemplate = requiresTemplate;

    internal void SetFilePathTemplate(string? filePathTemplate)
    {
        if (filePathTemplate is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePathTemplate);
        }

        FilePathTemplate = filePathTemplate;
    }

    internal void Update(
        string name,
        string kind,
        string? filePathTemplate,
        ComponentTypeKey? baseComponentType,
        bool requiresTemplate,
        ComponentCardinality? cardinality = null)
    {
        Rename(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        Kind = kind;
        SetFilePathTemplate(filePathTemplate);
        BaseComponentType = baseComponentType;
        RequiresTemplate = requiresTemplate;
        DeclaredCardinality = cardinality;
    }

    internal void AddPlaceholder(ComponentPlaceholder placeholder) => _placeholders.Add(placeholder);

    internal void ReplacePlaceholders(IReadOnlyList<ComponentPlaceholder>? placeholders)
    {
        var resolved = new List<ComponentPlaceholder>();
        foreach (var placeholder in placeholders ?? [])
        {
            if (resolved.Any(item => item.Id == placeholder.Id))
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholder.Id}' is declared more than once for component type '{Id}'.");
            }

            RejectNestedRecordFields(placeholder);
            ValidatePlaceholderShape(placeholder);
            resolved.Add(placeholder);
        }

        _placeholders.Clear();
        _placeholders.AddRange(resolved);
    }

    private static void RejectNestedRecordFields(ComponentPlaceholder placeholder)
    {
        foreach (var field in placeholder.Fields ?? [])
        {
            if (field.Kind == PlaceholderValueKind.Record)
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholder.Id}' field '{field.Id}' is a record; "
                    + "a record cannot contain another record.");
            }
        }
    }

    private static void ValidatePlaceholderShape(ComponentPlaceholder placeholder)
    {
        var path = $"Placeholder '{placeholder.Id}'";
        var fields = placeholder.Fields ?? [];
        if (placeholder.Kind == PlaceholderValueKind.Record && fields.Count == 0)
        {
            throw new InvalidOperationException($"{path} is a record and must declare at least one field.");
        }

        if (placeholder.Kind != PlaceholderValueKind.Record && fields.Count > 0)
        {
            throw new InvalidOperationException(
                $"{path} has the value type '{placeholder.Kind.ToWireValue()}' and cannot declare fields.");
        }

        ValidateFields(fields, path, depth: 1, recordDepth: 1);
    }

    private static void ValidateFields(
        IReadOnlyList<PlaceholderField> fields, string path, int depth, int recordDepth)
    {
        if (depth > MaxPlaceholderFieldDepth)
        {
            throw new InvalidOperationException(
                $"{path} nests more than {MaxPlaceholderFieldDepth} levels of fields.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (!seen.Add(field.Id))
            {
                throw new InvalidOperationException($"{path} declares the field '{field.Id}' more than once.");
            }

            var fieldPath = $"{path}.{field.Id}";
            var nested = field.Fields ?? [];
            if (field.Kind == PlaceholderValueKind.Record)
            {
                if (recordDepth >= 2)
                {
                    throw new InvalidOperationException(
                        $"{fieldPath} is a record nested inside another record; a record may contain "
                        + "at most one level of record.");
                }

                if (nested.Count == 0)
                {
                    throw new InvalidOperationException($"{fieldPath} is a record and must declare at least one field.");
                }
            }
            else if (nested.Count > 0)
            {
                throw new InvalidOperationException(
                    $"{fieldPath} has the value type '{field.Kind.ToWireValue()}' and cannot declare fields.");
            }

            if (nested.Count > 0)
            {
                ValidateFields(
                    nested, fieldPath, depth + 1,
                    recordDepth: field.Kind == PlaceholderValueKind.Record ? recordDepth + 1 : recordDepth);
            }
        }
    }

    internal void AddComponent(Component component) => _components.Add(component);

    internal void Validate(string moduleId)
    {
        foreach (var placeholder in _placeholders)
        {
            ValidatePlaceholderShape(placeholder);
        }

        if (_placeholders.Select(placeholder => placeholder.Id).Distinct(StringComparer.Ordinal).Count()
            != _placeholders.Count)
        {
            throw new InvalidOperationException(
                $"Placeholder '{_placeholders.GroupBy(item => item.Id, StringComparer.Ordinal).First(group => group.Count() > 1).Key}' "
                + $"is declared more than once for component type '{Id}'.");
        }

        if (_components.Select(component => component.Id).Distinct(StringComparer.Ordinal).Count()
            != _components.Count)
        {
            throw new InvalidOperationException($"Component ids are not unique in module '{moduleId}'.");
        }
    }
}

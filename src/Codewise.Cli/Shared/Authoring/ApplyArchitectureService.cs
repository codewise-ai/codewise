using System.Text;

namespace Codewise.Cli.Shared.Authoring;

/// <summary>
/// Applies one declarative architecture document through the existing use cases. The tool is
/// an orchestration over application behavior, not a second model: every write is validated
/// and persisted by the use case that owns it.
/// </summary>
public sealed class ApplyArchitectureService(
    IArchitectureRepository architectures,
    IComponentTypeTemplateStore templates,
    ITemplateValidator templateValidator,
    CreateArchitecture createArchitecture,
    CreateLayer createLayer,
    UpdateLayer updateLayer,
    GetComponentType getComponentType,
    CreateComponentType createComponentType,
    UpdateComponentType updateComponentType,
    SetComponentTypePathTemplate setPathTemplate,
    SetComponentTypeContentTemplate setContentTemplate,
    CreateCapabilityType createCapabilityType,
    UpdateCapabilityType updateCapabilityType,
    CreateCapabilitySlot createCapabilitySlot,
    UpdateCapabilitySlot updateCapabilitySlot)
{
    public ApplyResult Execute(ApplyArchitectureRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actions = new List<ApplyAction>();

        try
        {
            ValidateDocument(request);
            ApplyArchitecture(request, actions);
            return new(request.DryRun, true, actions, []);
        }
        catch (ApplyStepException exception)
        {
            return ApplyResult.Fail(request.DryRun, exception.Path, exception.Message, actions);
        }
        catch (Exception exception)
        {
            return ApplyResult.Fail(request.DryRun, PathOf(exception), exception.Message, actions);
        }
    }

    private static string PathOf(Exception exception) =>
        exception switch
        {
            ApplyStepException step => step.Path,
            ArgumentException { ParamName: not null } argument => argument.ParamName,
            _ => "request"
        };

    private void ApplyArchitecture(ApplyArchitectureRequest request, List<ApplyAction> actions)
    {
        var architectureId = request.ArchitectureId;
        var created = !architectures.Exists(architectureId);
        if (created)
        {
            Step("architecture", () => WhenApplying(
                request.DryRun,
                () => createArchitecture.Execute(new(architectureId, request.Name))));
            actions.Add(new("Architecture", architectureId, "created"));
        }
        else
        {
            actions.Add(new("Architecture", architectureId, "existing"));
        }

        var layerNodes = request.Layers ?? [];
        var createdLayers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var layer in layerNodes)
        {
            if (FindLayer(architectureId, layer.Id) is not null)
            {
                continue;
            }

            Step($"layers[{layer.Id}]", () => WhenApplying(
                request.DryRun,
                () => createLayer.Execute(new(architectureId, layer.Id, layer.Name, layer.Kind))));
            createdLayers.Add(layer.Id);
            actions.Add(new("Layer", Key(architectureId, layer.Id), "created"));
        }

        foreach (var layer in layerNodes)
        {
            if (createdLayers.Contains(layer.Id))
            {
                if ((layer.Dependencies?.Count ?? 0) > 0)
                {
                    var current = FindLayer(architectureId, layer.Id);
                    Step($"layers[{layer.Id}].dependencies", () => WhenApplying(
                        request.DryRun,
                        () => updateLayer.Execute(new(
                            architectureId,
                            layer.Id,
                            layer.Name,
                            layer.Kind ?? Wire(current?.Kind),
                            layer.Dependencies ?? []))));
                }

                continue;
            }

            var existing = FindLayer(architectureId, layer.Id)
                ?? throw new InvalidOperationException($"Layer '{layer.Id}' was not created.");
            Step($"layers[{layer.Id}]", () => WhenApplying(
                request.DryRun,
                () => updateLayer.Execute(new(
                    architectureId,
                    layer.Id,
                    layer.Name,
                    layer.Kind ?? Wire(existing.Kind),
                    layer.Dependencies ?? existing.Dependencies))));
            actions.Add(new("Layer", Key(architectureId, layer.Id), "updated"));
        }

        ApplyComponentTypes(request, actions);
        ApplyCapabilityTypes(request, actions);
    }

    private void ApplyComponentTypes(ApplyArchitectureRequest request, List<ApplyAction> actions)
    {
        var architectureId = request.ArchitectureId;
        var nodes = request.ComponentTypes ?? [];

        foreach (var node in OrderByBase(nodes))
        {
            var key = ComponentTypeKey.Create(architectureId, node.LayerId, node.Id);
            var current = FindComponentType(architectureId, node.LayerId, node.Id);
            if (current is null)
            {
                Step($"componentTypes[{node.LayerId}/{node.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => createComponentType.Execute(new(
                        architectureId,
                        node.LayerId,
                        node.Id,
                        node.Name,
                        node.Kind,
                        node.FilePathTemplate,
                        node.ContentTemplate,
                        node.BaseComponentTypeKey,
                        node.Placeholders,
                        node.RequiresTemplate ?? false))));
                actions.Add(new("ComponentType", key.ToString(), "created"));
                continue;
            }

            var details = getComponentType.Execute(
                new GetComponentTypeRequest(architectureId, node.LayerId, node.Id));
            Step($"componentTypes[{node.LayerId}/{node.Id}]", () => WhenApplying(
                request.DryRun,
                () => updateComponentType.Execute(new(
                    architectureId,
                    node.LayerId,
                    node.Id,
                    node.Name,
                    node.Kind ?? details.Kind,
                    node.BaseComponentTypeKey ?? details.BaseComponentTypeKey,
                    node.Placeholders ?? details.Placeholders,
                    node.RequiresTemplate ?? details.RequiresTemplate))));
            actions.Add(new("ComponentType", key.ToString(), "updated"));

            if (!string.IsNullOrWhiteSpace(node.FilePathTemplate))
            {
                Step($"componentTypes[{node.LayerId}/{node.Id}].filePathTemplate", () => WhenApplying(
                    request.DryRun,
                    () => setPathTemplate.Execute(new(
                        key,
                        new SpecificationUpdate(node.FilePathTemplate, null)))));
                actions.Add(new("PathTemplate", key.ToString(), "updated"));
            }

            if (!string.IsNullOrWhiteSpace(node.ContentTemplate))
            {
                var expected = ResolveContentHash(architectureId, node.LayerId, node.Id);
                Step($"componentTypes[{node.LayerId}/{node.Id}].contentTemplate", () => WhenApplying(
                    request.DryRun,
                    () => setContentTemplate.Execute(new(
                        key,
                        new SpecificationUpdate(node.ContentTemplate, expected)))));
                actions.Add(new("ContentTemplate", key.ToString(), "updated"));
            }
        }
    }

    private void ApplyCapabilityTypes(ApplyArchitectureRequest request, List<ApplyAction> actions)
    {
        var architectureId = request.ArchitectureId;
        foreach (var capabilityType in request.CapabilityTypes ?? [])
        {
            var key = $"{architectureId}/{capabilityType.Id}";
            var current = FindCapabilityType(architectureId, capabilityType.Id);
            if (current is null)
            {
                Step($"capabilityTypes[{capabilityType.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => createCapabilityType.Execute(
                        new(architectureId, capabilityType.Id, capabilityType.Name, capabilityType.Cardinality))));
                actions.Add(new("CapabilityType", key, "created"));
            }
            else
            {
                Step($"capabilityTypes[{capabilityType.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => updateCapabilityType.Execute(new(
                        architectureId,
                        capabilityType.Id,
                        capabilityType.Name,
                        capabilityType.Cardinality ?? current.Cardinality.ToWire()))));
                actions.Add(new("CapabilityType", key, "updated"));
            }

            foreach (var slot in capabilityType.Slots ?? [])
            {
                var slotKey = $"{key}/slots/{slot.Id}";
                var live = FindCapabilityType(architectureId, capabilityType.Id);
                if (live?.Slots.Any(item => item.Id == slot.Id) == true)
                {
                    Step($"capabilityTypes[{capabilityType.Id}].slots[{slot.Id}]", () => WhenApplying(
                        request.DryRun,
                        () => updateCapabilitySlot.Execute(new(
                            architectureId,
                            capabilityType.Id,
                            slot.Id,
                            slot.Optional,
                            slot.ComponentTypeKey,
                            slot.PlaceholderValues))));
                    actions.Add(new("CapabilitySlot", slotKey, "updated"));
                }
                else
                {
                    Step($"capabilityTypes[{capabilityType.Id}].slots[{slot.Id}]", () => WhenApplying(
                        request.DryRun,
                        () => createCapabilitySlot.Execute(new(
                            architectureId,
                            capabilityType.Id,
                            slot.Id,
                            slot.Optional,
                            slot.ComponentTypeKey,
                            slot.PlaceholderValues))));
                    actions.Add(new("CapabilitySlot", slotKey, "created"));
                }
            }
        }
    }

    private void ValidateDocument(ApplyArchitectureRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ArchitectureId))
        {
            throw new ArgumentException("An architecture id is required.", nameof(request.ArchitectureId));
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("An architecture name is required.", nameof(request.Name));
        }

        var layerNodes = request.Layers ?? [];
        EnsureUnique(layerNodes.Select(item => item.Id), "layers");

        var architecture = architectures.Exists(request.ArchitectureId)
            ? architectures.LoadArchitecture(request.ArchitectureId)
            : null;
        var knownLayers = new HashSet<string>(layerNodes.Select(item => item.Id), StringComparer.Ordinal);
        if (architecture is not null)
        {
            knownLayers.UnionWith(architecture.Layers.Select(item => item.Id));
        }

        foreach (var layer in layerNodes)
        {
            foreach (var dependency in layer.Dependencies ?? [])
            {
                if (!knownLayers.Contains(dependency))
                {
                    throw new ArgumentException(
                        $"Layer '{layer.Id}' depends on unknown layer '{dependency}'.",
                        $"layers[{layer.Id}].dependencies");
                }
            }
        }

        var typeNodes = request.ComponentTypes ?? [];
        var typeKeys = new HashSet<string>(
            typeNodes.Select(item => $"{item.LayerId}/{item.Id}"), StringComparer.Ordinal);
        if (architecture is not null)
        {
            foreach (var layer in architecture.Layers)
            {
                foreach (var type in layer.ComponentTypes)
                {
                    typeKeys.Add($"{layer.Id}/{type.Id}");
                }
            }
        }

        foreach (var node in typeNodes)
        {
            if (!knownLayers.Contains(node.LayerId))
            {
                throw new ArgumentException(
                    $"Component type '{node.Id}' uses unknown layer '{node.LayerId}'.",
                    $"componentTypes[{node.LayerId}/{node.Id}].layerId");
            }

            if (!string.IsNullOrWhiteSpace(node.BaseComponentTypeKey))
            {
                var baseKey = ComponentTypeKey.Parse(
                    node.BaseComponentTypeKey, nameof(node.BaseComponentTypeKey));
                if (!string.Equals(baseKey.ArchitectureId, request.ArchitectureId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        $"Base type '{node.BaseComponentTypeKey}' belongs to another architecture.",
                        $"componentTypes[{node.LayerId}/{node.Id}].baseComponentTypeKey");
                }

                if (!typeKeys.Contains($"{baseKey.LayerId}/{baseKey.ComponentTypeId}"))
                {
                    throw new ArgumentException(
                        $"Base type '{node.BaseComponentTypeKey}' is unknown.",
                        $"componentTypes[{node.LayerId}/{node.Id}].baseComponentTypeKey");
                }
            }

            ValidateTemplate(
                node.FilePathTemplate,
                $"componentTypes[{node.LayerId}/{node.Id}].filePathTemplate");
            ValidateTemplate(
                node.ContentTemplate,
                $"componentTypes[{node.LayerId}/{node.Id}].contentTemplate");

            if (node.RequiresTemplate == true
                && string.IsNullOrWhiteSpace(node.ContentTemplate)
                && string.IsNullOrWhiteSpace(node.BaseComponentTypeKey))
            {
                throw new ArgumentException(
                    "A component type that requires a template must declare contentTemplate or inherit one.",
                    $"componentTypes[{node.LayerId}/{node.Id}].contentTemplate");
            }
        }

        var capabilityTypes = request.CapabilityTypes ?? [];
        EnsureUnique(capabilityTypes.Select(item => item.Id), "capabilityTypes");
        foreach (var capabilityType in capabilityTypes)
        {
            EnsureUnique(
                (capabilityType.Slots ?? []).Select(item => item.Id),
                $"capabilityTypes[{capabilityType.Id}].slots");
            if (!string.IsNullOrWhiteSpace(capabilityType.Cardinality))
            {
                try
                {
                    CapabilityCardinalities.Parse(
                        capabilityType.Cardinality, nameof(capabilityType.Cardinality));
                }
                catch (ArgumentException)
                {
                    throw new ArgumentException(
                        $"Capability cardinality '{capabilityType.Cardinality}' must be one of: "
                        + $"{CapabilityCardinalities.ManyValue}, {CapabilityCardinalities.OnePerBoundaryValue}, "
                        + $"{CapabilityCardinalities.OnePerLayerValue}, {CapabilityCardinalities.OnePerModuleValue}.",
                        $"capabilityTypes[{capabilityType.Id}].cardinality");
                }
            }

            foreach (var slot in capabilityType.Slots ?? [])
            {
                if (string.IsNullOrWhiteSpace(slot.ComponentTypeKey))
                {
                    continue;
                }

                var slotKey = ComponentTypeKey.Parse(
                    slot.ComponentTypeKey, nameof(slot.ComponentTypeKey));
                if (!string.Equals(slotKey.ArchitectureId, request.ArchitectureId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        $"Slot type '{slot.ComponentTypeKey}' belongs to another architecture.",
                        $"capabilityTypes[{capabilityType.Id}].slots[{slot.Id}].componentTypeKey");
                }

                if (!typeKeys.Contains($"{slotKey.LayerId}/{slotKey.ComponentTypeId}"))
                {
                    throw new ArgumentException(
                        $"Slot type '{slot.ComponentTypeKey}' is unknown.",
                        $"capabilityTypes[{capabilityType.Id}].slots[{slot.Id}].componentTypeKey");
                }
            }
        }
    }

    private void ValidateTemplate(string? content, string path)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        var errors = templateValidator.Validate(content);
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors), path);
        }
    }

    private static IReadOnlyList<ApplyComponentType> OrderByBase(
        IReadOnlyList<ApplyComponentType> nodes)
    {
        var byKey = nodes.ToDictionary(
            item => $"{item.LayerId}/{item.Id}", StringComparer.Ordinal);
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        var ordered = new List<ApplyComponentType>();

        void Visit(ApplyComponentType node)
        {
            var key = $"{node.LayerId}/{node.Id}";
            if (state.TryGetValue(key, out var current))
            {
                if (current == 1)
                {
                    throw new ArgumentException(
                        $"Component type inheritance contains a cycle at '{key}'.",
                        $"componentTypes[{key}]");
                }

                return;
            }

            state[key] = 1;
            if (!string.IsNullOrWhiteSpace(node.BaseComponentTypeKey))
            {
                var baseKey = ComponentTypeKey.Parse(
                    node.BaseComponentTypeKey, nameof(node.BaseComponentTypeKey));
                var baseNode = $"{baseKey.LayerId}/{baseKey.ComponentTypeId}";
                if (byKey.TryGetValue(baseNode, out var parent))
                {
                    Visit(parent);
                }
            }

            state[key] = 2;
            ordered.Add(node);
        }

        foreach (var node in nodes)
        {
            Visit(node);
        }

        return ordered;
    }

    private string? ResolveContentHash(
        string architectureId,
        string layerId,
        string componentTypeId)
    {
        var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
        if (templates.ComponentTypeTemplateExists(key))
        {
            return templates.ReadComponentTypeTemplate(key).Sha256;
        }

        var architecture = architectures.LoadArchitecture(architectureId);
        var hierarchy = architecture.GetComponentTypeHierarchy(layerId, componentTypeId);
        return templates.FindComponentTypeTemplate(
            hierarchy.Select(architecture.GetComponentTypeKey).ToArray())?.Sha256;
    }

    private Layer? FindLayer(string architectureId, string layerId) =>
        architectures.Exists(architectureId)
            ? architectures.LoadArchitecture(architectureId).Layers
                .FirstOrDefault(item => item.Id == layerId)
            : null;

    private ComponentType? FindComponentType(
        string architectureId,
        string layerId,
        string componentTypeId) =>
        architectures.Exists(architectureId)
            ? architectures.LoadArchitecture(architectureId).Layers
                .FirstOrDefault(item => item.Id == layerId)?.ComponentTypes
                .FirstOrDefault(item => item.Id == componentTypeId)
            : null;

    private CapabilityType? FindCapabilityType(string architectureId, string capabilityTypeId) =>
        architectures.Exists(architectureId)
            ? architectures.LoadArchitecture(architectureId).CapabilityTypes
                .FirstOrDefault(item => item.Id == capabilityTypeId)
            : null;

    private static string Key(string architectureId, string layerId) =>
        $"{architectureId}/{layerId}";

    private static string? Wire(LayerKind? kind) =>
        kind?.ToString().ToLowerInvariant();

    private static void WhenApplying(bool dryRun, Action action)
    {
        if (!dryRun)
        {
            action();
        }
    }

    private static void Step(string path, Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            throw new ApplyStepException(path, exception);
        }
    }

    private static void EnsureUnique(IEnumerable<string> ids, string path)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An id cannot be empty.", path);
            }

            if (!seen.Add(id))
            {
                throw new ArgumentException($"The id '{id}' is declared more than once.", path);
            }
        }
    }
}

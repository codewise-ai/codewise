using Codewise.Application.Shared.Contracts;
using Codewise.Application.Shared.Ports;
using Codewise.Model.ArchitectureModel;
using Codewise.Model.BoundaryCatalog;

namespace Codewise.Cli.Shared.Authoring;

/// <summary>
/// Applies one declarative system-design document through the existing use cases:
/// boundaries, modules, components and capabilities, in dependency order. Every write is
/// validated and persisted by the use case that owns it.
/// </summary>
public sealed class ApplySystemDesignService(
    IBoundaryCatalogRepository boundaries,
    IModuleRepository modules,
    IArchitectureRepository architectures,
    IProjectSourceFileReader projectFiles,
    IPlaceholderValueStore placeholderValues,
    IPlaceholderValueFormat placeholderFormat,
    PlaceholderValueBinder placeholderBinder,
    CreateBoundary createBoundary,
    UpdateBoundary updateBoundary,
    CreateModule createModule,
    SetComponent setComponent,
    SetCapability setCapability)
{
    public ApplyResult Execute(ApplySystemDesignRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actions = new List<ApplyAction>();

        try
        {
            ValidateDocument(request);
            ApplyBoundaries(request, actions);
            ApplyModules(request, actions);
            ApplyComponents(request, actions);
            ApplyCapabilities(request, actions);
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

    private void ApplyBoundaries(ApplySystemDesignRequest request, List<ApplyAction> actions)
    {
        var created = new HashSet<string>(StringComparer.Ordinal);
        foreach (var boundary in OrderByParent(request.Boundaries ?? []))
        {
            var current = FindBoundary(boundary.Id);
            if (current is null)
            {
                Step($"boundaries[{boundary.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => createBoundary.Execute(new(
                        boundary.Id,
                        boundary.Name,
                        boundary.ParentBoundaryId))));
                created.Add(boundary.Id);
                actions.Add(new("Boundary", boundary.Id, "created"));
            }
            else
            {
                Step($"boundaries[{boundary.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => updateBoundary.Execute(new(
                        boundary.Id,
                        boundary.Name,
                        boundary.Dependencies ?? current.Dependencies,
                        boundary.ParentBoundaryId ?? current.ParentBoundaryId))));
                actions.Add(new("Boundary", boundary.Id, "updated"));
            }
        }

        foreach (var boundary in request.Boundaries ?? [])
        {
            if (!created.Contains(boundary.Id) || (boundary.Dependencies?.Count ?? 0) == 0)
            {
                continue;
            }

            var current = FindBoundary(boundary.Id);
            Step($"boundaries[{boundary.Id}].dependencies", () => WhenApplying(
                request.DryRun,
                () => updateBoundary.Execute(new(
                    boundary.Id,
                    boundary.Name,
                    boundary.Dependencies ?? [],
                    boundary.ParentBoundaryId ?? current?.ParentBoundaryId))));
        }
    }

    private void ApplyModules(ApplySystemDesignRequest request, List<ApplyAction> actions)
    {
        foreach (var node in request.Modules ?? [])
        {
            var current = FindModule(node.Id);
            if (current is null)
            {
                Step($"modules[{node.Id}]", () => WhenApplying(
                    request.DryRun,
                    () => createModule.Execute(new(
                        node.Id, node.Name, node.ArchitectureId, node.RootPath))));
                actions.Add(new("Module", node.Id, "created"));
                ApplyBindings(node, request.DryRun, actions);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(node.ArchitectureId)
                && !string.Equals(current.ArchitectureId, node.ArchitectureId, StringComparison.Ordinal))
            {
                throw new ApplyStepException(
                    $"modules[{node.Id}].architectureId",
                    new InvalidOperationException(
                        $"Module '{node.Id}' already uses architecture '{current.ArchitectureId}'."));
            }

            var rootChanged = node.RootPath is not null
                && ModuleRootPath.Create(node.RootPath) != current.RootPath;
            if (rootChanged)
            {
                Step($"modules[{node.Id}].rootPath", () => WhenApplying(request.DryRun, () =>
                {
                    var module = modules.LoadModule(node.Id);
                    module.SetRootPath(node.RootPath);
                    modules.Save(module);
                }));
                actions.Add(new("Module", node.Id, "updated"));
            }
            else
            {
                actions.Add(new("Module", node.Id, "existing"));
            }

            ApplyBindings(node, request.DryRun, actions);
        }
    }

    private void ApplyBindings(ApplyModule node, bool dryRun, List<ApplyAction> actions)
    {
        foreach (var binding in node.Boundaries ?? [])
        {
            var path = $"modules[{node.Id}].boundaries[{binding.Id}]";
            Step(path, () => WhenApplying(dryRun, () =>
            {
                var module = modules.LoadModule(node.Id);
                var existing = module.BoundaryBindings
                    .FirstOrDefault(item => item.Id == binding.Id);
                if (existing is null)
                {
                    module.AddBoundaryBinding(binding.Id, binding.Name, binding.TargetBoundaryId);
                }
                else
                {
                    module.UpdateBoundaryBinding(
                        binding.Id, binding.Id, binding.Name, binding.TargetBoundaryId);
                }

                modules.Save(module);
            }));
            actions.Add(new("BoundaryBinding", $"{node.Id}/{binding.Id}",
                dryRun ? "planned" : "applied"));
        }
    }

    private void ApplyComponents(ApplySystemDesignRequest request, List<ApplyAction> actions)
    {
        foreach (var node in request.Components ?? [])
        {
            var exists = FindComponent(node.ModuleId, node.LayerId, node.ComponentTypeId, node.ComponentId) is not null;
            if (request.DryRun)
            {
                Step($"components[{node.ModuleId}/{node.ComponentId}]", () => ValidateComponent(node, request));
                actions.Add(new("Component", $"{node.ModuleId}/{node.ComponentId}",
                    exists ? "existing" : "created"));
                continue;
            }

            var result = ExecuteStep(
                $"components[{node.ModuleId}/{node.ComponentId}]",
                () => setComponent.Execute(new(
                    node.ModuleId,
                    node.LayerId,
                    node.ComponentTypeId,
                    node.ComponentId,
                    node.Name,
                    EnsureBinding(node.ModuleId, node.BoundaryId),
                    node.SourcePath,
                    node.PlaceholderValues ?? new Dictionary<string, string>())));
            actions.Add(new("Component", $"{node.ModuleId}/{node.ComponentId}",
                result.Created ? "created" : "updated"));
        }
    }

    private void ApplyCapabilities(ApplySystemDesignRequest request, List<ApplyAction> actions)
    {
        foreach (var node in request.Capabilities ?? [])
        {
            var key = $"{node.ModuleId}/{node.CapabilityTypeId}/{node.CapabilityId}";
            if (request.DryRun)
            {
                Step($"capabilities[{key}]", () => ValidateCapability(node, request));
                actions.Add(new("Capability", key, "planned"));
                continue;
            }

            var result = ExecuteStep(
                $"capabilities[{key}]",
                () => setCapability.Execute(new(
                    node.ModuleId,
                    node.CapabilityTypeId,
                    node.CapabilityId,
                    node.Name,
                    (node.Components ?? []).Select(component => new CapabilityComponentInput(
                        component.SlotId,
                        component.ComponentId,
                        component.LayerId,
                        component.BoundaryId)).ToArray())));
            actions.Add(new("Capability", key, result.Created ? "created" : "updated"));
        }
    }

    private void ValidateDocument(ApplySystemDesignRequest request)
    {
        var boundaryNodes = request.Boundaries ?? [];
        EnsureUnique(boundaryNodes.Select(item => item.Id), "boundaries");

        var knownBoundaries = new HashSet<string>(
            boundaryNodes.Select(item => item.Id), StringComparer.Ordinal);
        knownBoundaries.UnionWith(boundaries.Read().Boundaries.Select(item => item.Id));
        foreach (var boundary in boundaryNodes)
        {
            if (!string.IsNullOrWhiteSpace(boundary.ParentBoundaryId)
                && !knownBoundaries.Contains(boundary.ParentBoundaryId))
            {
                throw new ArgumentException(
                    $"Boundary '{boundary.Id}' has unknown parent '{boundary.ParentBoundaryId}'.",
                    $"boundaries[{boundary.Id}].parentBoundaryId");
            }

            foreach (var dependency in boundary.Dependencies ?? [])
            {
                if (!knownBoundaries.Contains(dependency))
                {
                    throw new ArgumentException(
                        $"Boundary '{boundary.Id}' depends on unknown boundary '{dependency}'.",
                        $"boundaries[{boundary.Id}].dependencies");
                }
            }
        }

        var moduleNodes = request.Modules ?? [];
        EnsureUnique(moduleNodes.Select(item => item.Id), "modules");
        foreach (var module in moduleNodes)
        {
            if (module.RootPath is not null)
            {
                ModuleRootPath parsedRoot;
                try
                {
                    parsedRoot = ModuleRootPath.Create(module.RootPath);
                }
                catch (ArgumentException exception)
                {
                    throw new ArgumentException(
                        exception.Message,
                        $"modules[{module.Id}].rootPath");
                }

                var currentModule = FindModule(module.Id);
                if (currentModule is not null
                    && parsedRoot != currentModule.RootPath
                    && currentModule.Components.Count > 0)
                {
                    throw new ArgumentException(
                        $"Module '{module.Id}' still has components; its root path cannot be changed.",
                        $"modules[{module.Id}].rootPath");
                }
            }

            var bindings = module.Boundaries ?? [];
            EnsureUnique(bindings.Select(item => item.Id), $"modules[{module.Id}].boundaries");
            EnsureUnique(
                bindings.Select(item => item.TargetBoundaryId),
                $"modules[{module.Id}].boundaries.targetBoundaryId");
            foreach (var binding in bindings)
            {
                if (!knownBoundaries.Contains(binding.TargetBoundaryId))
                {
                    throw new ArgumentException(
                        $"Boundary '{binding.TargetBoundaryId}' does not exist.",
                        $"modules[{module.Id}].boundaries[{binding.Id}].targetBoundaryId");
                }
            }
        }

        var componentNodes = request.Components ?? [];
        EnsureUnique(
            componentNodes.Select(item => $"{item.ModuleId}/{item.ComponentId}"),
            "components");
        foreach (var component in componentNodes)
        {
            if (!projectFiles.Exists(component.SourcePath))
            {
                throw new ArgumentException(
                    $"The source file '{component.SourcePath}' does not exist.",
                    $"components[{component.ModuleId}/{component.ComponentId}].sourcePath");
            }
        }

        EnsureUnique(
            (request.Capabilities ?? [])
                .Select(item => $"{item.ModuleId}/{item.CapabilityTypeId}/{item.CapabilityId}"),
            "capabilities");
    }

    private void ValidateComponent(ApplyComponent node, ApplySystemDesignRequest request)
    {
        if (!projectFiles.Exists(node.SourcePath))
        {
            throw new FileNotFoundException(
                $"The source file '{node.SourcePath}' does not exist.", node.SourcePath);
        }

        var module = FindModule(node.ModuleId);
        if (module is null
            && !(request.Modules ?? []).Any(item => item.Id == node.ModuleId))
        {
            throw new KeyNotFoundException($"Module '{node.ModuleId}' does not exist and is not declared.");
        }

        var architectureId = module?.ArchitectureId
            ?? (request.Modules ?? []).FirstOrDefault(item => item.Id == node.ModuleId)?.ArchitectureId
            ?? node.ModuleId;
        if (!architectures.Exists(architectureId))
        {
            throw new KeyNotFoundException(
                $"Architecture '{architectureId}' does not exist; apply the architecture first.");
        }

        var architecture = architectures.LoadArchitecture(architectureId);
        var layer = architecture.Layers.FirstOrDefault(item => item.Id == node.LayerId)
            ?? throw new KeyNotFoundException(
                $"Layer '{node.LayerId}' does not exist in architecture '{architectureId}'.");
        if (!layer.ComponentTypes.Any(item => item.Id == node.ComponentTypeId))
        {
            throw new KeyNotFoundException(
                $"Component type '{node.ComponentTypeId}' does not exist in layer '{node.LayerId}'.");
        }

        if (FindBoundary(node.BoundaryId) is null
            && !(request.Boundaries ?? []).Any(item => item.Id == node.BoundaryId))
        {
            throw new KeyNotFoundException($"Boundary '{node.BoundaryId}' does not exist and is not declared.");
        }

        var hierarchy = architecture.GetComponentTypeHierarchy(node.LayerId, node.ComponentTypeId);
        var declared = hierarchy[0].EffectivePlaceholders(hierarchy);
        _ = BindPlaceholderValues(
            declared,
            node.PlaceholderValues ?? new Dictionary<string, string>(),
            $"Component '{node.ComponentId}'");
    }

    private void ValidateCapability(ApplyCapability node, ApplySystemDesignRequest request)
    {
        var module = FindModule(node.ModuleId);
        if (module is null
            && !(request.Modules ?? []).Any(item => item.Id == node.ModuleId))
        {
            throw new KeyNotFoundException($"Module '{node.ModuleId}' does not exist and is not declared.");
        }

        var architectureId = module?.ArchitectureId
            ?? (request.Modules ?? []).FirstOrDefault(item => item.Id == node.ModuleId)?.ArchitectureId
            ?? node.ModuleId;
        if (!architectures.Exists(architectureId))
        {
            throw new KeyNotFoundException(
                $"Architecture '{architectureId}' does not exist; apply the architecture first.");
        }

        var architecture = architectures.LoadArchitecture(architectureId);
        var capabilityType = architecture.CapabilityTypes
            .FirstOrDefault(item => item.Id == node.CapabilityTypeId)
            ?? throw new KeyNotFoundException(
                $"Capability type '{node.CapabilityTypeId}' does not exist.");
        var components = node.Components ?? [];
        if (components.Count == 0)
        {
            throw new InvalidOperationException(
                $"Capability '{node.CapabilityId}' must declare at least one component.");
        }

        var seenSlots = new HashSet<string>(StringComparer.Ordinal);
        foreach (var component in components)
        {
            if (!seenSlots.Add(component.SlotId))
            {
                throw new InvalidOperationException(
                    $"Capability '{node.CapabilityId}' references slot '{component.SlotId}' more than once.");
            }

            var slot = capabilityType.Slots.FirstOrDefault(item => item.Id == component.SlotId)
                ?? throw new KeyNotFoundException(
                    $"Slot '{component.SlotId}' does not exist in capability type '{node.CapabilityTypeId}'.");
            var componentTypeKey = ComponentTypeKeyFor(
                node.ModuleId, component.ComponentId, request, architectureId);
            if (!string.Equals(slot.ComponentTypeId, componentTypeKey, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Slot '{component.SlotId}' requires component type '{slot.ComponentTypeId}', "
                    + $"but component '{component.ComponentId}' has type '{componentTypeKey}'.");
            }

            if (string.IsNullOrWhiteSpace(slot.ComponentTypeId))
            {
                continue;
            }

            var slotTypeKey = ComponentTypeKey.Parse(
                slot.ComponentTypeId, nameof(slot.ComponentTypeId));
            if (!string.Equals(component.LayerId, slotTypeKey.LayerId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Capability component '{component.ComponentId}' declares layer '{component.LayerId}', "
                    + $"but slot '{component.SlotId}' requires layer '{slotTypeKey.LayerId}'.");
            }

            var hierarchy = architecture.GetComponentTypeHierarchy(
                slotTypeKey.LayerId, slotTypeKey.ComponentTypeId);
            var declared = hierarchy[0].EffectivePlaceholders(hierarchy);
            var planned = (request.Components ?? []).FirstOrDefault(item =>
                item.ModuleId == node.ModuleId
                && item.ComponentId == component.ComponentId
                && item.LayerId == slotTypeKey.LayerId
                && item.ComponentTypeId == slotTypeKey.ComponentTypeId);
            var existing = FindComponent(
                node.ModuleId, slotTypeKey.LayerId, slotTypeKey.ComponentTypeId, component.ComponentId);
            if (planned is null && existing is null)
            {
                throw new KeyNotFoundException(
                    $"Component '{component.ComponentId}' was not found in module '{node.ModuleId}'.");
            }

            if (planned is not null)
            {
                var plannedValues = BindPlaceholderValues(
                    declared,
                    planned.PlaceholderValues ?? new Dictionary<string, string>(),
                    $"Component '{planned.ComponentId}'");
                foreach (var forced in slot.PlaceholderValues)
                {
                    var placeholder = declared.SingleOrDefault(item => item.Id == forced.Id)
                        ?? throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{forced.Id}', but component type "
                            + $"'{slot.ComponentTypeId}' does not declare it.");
                    var forcedAsset = ReadSlotPlaceholderValue(
                        architectureId, node.CapabilityTypeId, slot.Id, forced, placeholder);
                    if (!plannedValues.TryGetValue(forced.Id, out var plannedValue)
                        || !ValuesEquivalent(forcedAsset.Value, plannedValue, placeholder))
                    {
                        throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{forced.Id}' of component type "
                            + $"'{slot.ComponentTypeId}', but component '{component.ComponentId}' has a different value.");
                    }
                }
            }
            else
            {
                foreach (var forced in slot.PlaceholderValues)
                {
                    var placeholder = declared.SingleOrDefault(item => item.Id == forced.Id)
                        ?? throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{forced.Id}', but component type "
                            + $"'{slot.ComponentTypeId}' does not declare it.");
                    _ = ReadSlotPlaceholderValue(
                        architectureId, node.CapabilityTypeId, slot.Id, forced, placeholder);
                    var tracked = existing!.PlaceholderValues.SingleOrDefault(
                        value => value.Id == forced.Id)
                        ?? throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{forced.Id}' on component "
                            + $"'{component.ComponentId}', but the component has no stored value for it.");
                    if (!string.Equals(tracked.Sha256, forced.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Slot '{slot.Id}' forces placeholder '{forced.Id}' of component type "
                            + $"'{slot.ComponentTypeId}' to the declared value, but component "
                            + $"'{component.ComponentId}' has a different value.");
                    }

                    var componentKey = ComponentKey.Create(
                        node.ModuleId, slotTypeKey.LayerId, slotTypeKey.ComponentTypeId, component.ComponentId);
                    var componentValueKey = PlaceholderValueKey.Create(
                        componentKey, slotTypeKey, forced.Id);
                    var componentAsset = placeholderValues.Read(componentValueKey, placeholder)
                        ?? throw new InvalidOperationException(
                            $"Component '{component.ComponentId}' has no stored value for placeholder '{forced.Id}'.");
                    if (!string.Equals(componentAsset.Sha256, tracked.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Component '{component.ComponentId}' placeholder '{forced.Id}' hash does not match the model.");
                    }
                }
            }
        }
    }

    private PlaceholderValueAsset ReadSlotPlaceholderValue(
        string architectureId,
        string capabilityTypeId,
        string slotId,
        CapabilitySlotPlaceholderValue forced,
        ComponentPlaceholder placeholder)
    {
        var forcedKey = PlaceholderValueKey.Create(
            architectureId, capabilityTypeId, slotId, forced.Id);
        var asset = placeholderValues.Read(forcedKey, placeholder)
            ?? throw new InvalidOperationException(
                $"Slot '{slotId}' forces placeholder '{forced.Id}', but its stored value is missing.");
        if (!string.Equals(asset.Sha256, forced.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Slot '{slotId}' forces placeholder '{forced.Id}', but its stored value hash does not match the model.");
        }

        return asset;
    }

    private IReadOnlyDictionary<string, object?> BindPlaceholderValues(
        IReadOnlyList<ComponentPlaceholder> declared,
        IReadOnlyDictionary<string, string> rawValues,
        string subject)
    {
        var declaredIds = declared.Select(placeholder => placeholder.Id).ToHashSet(StringComparer.Ordinal);
        var missing = declaredIds.Where(id => !rawValues.ContainsKey(id)).ToArray();
        var undeclared = rawValues.Keys.Where(id => !declaredIds.Contains(id)).ToArray();
        var errors = new List<string>();
        if (missing.Length > 0)
        {
            errors.Add($"{subject} is missing placeholder values: {string.Join(", ", missing)}.");
        }

        if (undeclared.Length > 0)
        {
            errors.Add($"{subject} has values for undeclared placeholders: {string.Join(", ", undeclared)}.");
        }

        var parsed = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var placeholder in declared.Where(item => rawValues.ContainsKey(item.Id)))
        {
            if (!placeholderFormat.TryParse(
                    rawValues[placeholder.Id],
                    $"placeholders[\"{placeholder.Id}\"]",
                    out var value,
                    out var parseErrors)
                || parseErrors.Count > 0)
            {
                errors.AddRange(parseErrors);
                continue;
            }

            parsed[placeholder.Id] = value;
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        var binding = placeholderBinder.Bind(declared, parsed);
        if (!binding.IsValid)
        {
            var hints = declared
                .Where(placeholder => binding.Errors.Any(error => error.StartsWith(
                    $"placeholders[\"{placeholder.Id}\"]", StringComparison.Ordinal)))
                .Select(PlaceholderValueBinder.Describe);
            throw new InvalidOperationException(
                string.Join("; ", binding.Errors.Concat(hints)));
        }

        return binding.Values;
    }

    private bool ValuesEquivalent(
        object? left,
        object? right,
        ComponentPlaceholder placeholder) =>
        string.Equals(
            placeholderFormat.Format(left, placeholder),
            placeholderFormat.Format(right, placeholder),
            StringComparison.Ordinal);

    private string? ComponentTypeKeyFor(
        string moduleId,
        string componentId,
        ApplySystemDesignRequest request,
        string architectureId)
    {
        var module = FindModule(moduleId);
        if (module is not null && module.Components.Any(item => item.Id == componentId))
        {
            return module.GetComponentTypeKey(componentId).ToString();
        }

        var component = (request.Components ?? [])
            .FirstOrDefault(item => item.ModuleId == moduleId && item.ComponentId == componentId);
        return component is null
            ? null
            : ComponentTypeKey.Create(architectureId, component.LayerId, component.ComponentTypeId).ToString();
    }

    private Boundary? FindBoundary(string boundaryId) =>
        boundaries.Read().Boundaries.FirstOrDefault(item => item.Id == boundaryId);

    private Module? FindModule(string moduleId)
    {
        var all = modules.Read();
        return all.FirstOrDefault(item => item.Id == moduleId)
            ?? all.FirstOrDefault(item => item.ArchitectureId == moduleId);
    }

    private Component? FindComponent(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId)
    {
        var module = FindModule(moduleId);
        return module?
            .Layers.SingleOrDefault(item => item.Id == layerId)?
            .ComponentTypes.SingleOrDefault(item => item.Id == componentTypeId)?
            .Components.FirstOrDefault(item => item.Id == componentId);
    }

    private static IReadOnlyList<ApplyBoundary> OrderByParent(
        IReadOnlyList<ApplyBoundary> nodes)
    {
        var byId = nodes.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        var ordered = new List<ApplyBoundary>();

        void Visit(ApplyBoundary node)
        {
            if (state.TryGetValue(node.Id, out var current))
            {
                if (current == 1)
                {
                    throw new ArgumentException(
                        $"Boundary parent chain contains a cycle at '{node.Id}'.",
                        $"boundaries[{node.Id}]");
                }

                return;
            }

            state[node.Id] = 1;
            if (!string.IsNullOrWhiteSpace(node.ParentBoundaryId)
                && byId.TryGetValue(node.ParentBoundaryId, out var parent))
            {
                Visit(parent);
            }

            state[node.Id] = 2;
            ordered.Add(node);
        }

        foreach (var node in nodes)
        {
            Visit(node);
        }

        return ordered;
    }

    /// <summary>
    /// Authoring documents reference workspace boundaries. A module's components need a local
    /// binding, so applying creates one with the workspace id and name when it is missing.
    /// </summary>
    private string EnsureBinding(string moduleId, string boundaryId)
    {
        var module = modules.LoadModule(moduleId);
        var existing = module.BoundaryBindings
            .FirstOrDefault(binding => binding.TargetBoundaryId == boundaryId);
        if (existing is not null)
        {
            return existing.Id;
        }

        var boundary = FindBoundary(boundaryId)
            ?? throw new KeyNotFoundException($"Boundary '{boundaryId}' does not exist.");
        module.AddBoundaryBinding(boundaryId, boundary.Name, boundaryId);
        modules.Save(module);
        return boundaryId;
    }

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

    private static T ExecuteStep<T>(string path, Func<T> action)
    {
        try
        {
            return action();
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

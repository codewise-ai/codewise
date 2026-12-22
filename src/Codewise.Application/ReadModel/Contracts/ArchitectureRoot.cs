
using Codewise.Model.BoundaryCatalog;
using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;
using BoundaryEntity = Codewise.Model.BoundaryCatalog.Boundary;

namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureRoot(
    IReadOnlyList<ArchitectureModule> modules,
    IReadOnlyList<ArchitectureBoundary> boundaries,
    IReadOnlyList<ArchitectureDefinition> architectures)
    : ArchitectureModelItem(string.Empty, null, null, "Architecture")
{
    public IReadOnlyList<ArchitectureModule> Modules { get; } = modules;
    public IReadOnlyList<ArchitectureBoundary> Boundaries { get; } = boundaries;
    public IReadOnlyList<ArchitectureDefinition> Architectures { get; } = architectures;
}

internal static class ArchitectureReadModelMapper
{
    public static ArchitectureRoot Map(
        IReadOnlyList<Module> modules,
        BoundaryCatalogModel boundaries,
        ArchitectureReadModelRequest request,
        IReadOnlyList<Architecture>? architectures = null,
        IPlaceholderValueStore? placeholderValues = null,
        IPlaceholderValueFormat? placeholderFormat = null)
    {
        var builder = new Builder(modules, boundaries, placeholderValues, placeholderFormat, architectures);
        var moduleItems = request.ModuleIds.Count == 0
            ? []
            : modules
                .Where(module => request.ModuleIds.Contains(null) || request.ModuleIds.Contains(module.Id))
                .Select(builder.MapModule).ToArray();
        var boundaryIds = request.BoundaryIds ?? [];
        var boundaryItems = boundaryIds.Count == 0
            ? []
            : boundaries.Boundaries
                .Where(boundary => boundaryIds.Contains(null) || boundaryIds.Contains(boundary.Id))
                .Select(builder.MapBoundary).ToArray();
        var architectureIds = request.ArchitectureIds ?? [];
        var architectureItems = architectureIds.Count == 0 || architectures is null
            ? []
            : architectures
                .Where(architecture =>
                    architectureIds.Contains(null) || architectureIds.Contains(architecture.Id))
                .Select(builder.MapArchitecture).ToArray();
        return new ArchitectureRoot(moduleItems, boundaryItems, architectureItems);
    }

    private sealed class Builder(
        IReadOnlyList<Module> modules,
        BoundaryCatalogModel boundaries,
        IPlaceholderValueStore? placeholderValues,
        IPlaceholderValueFormat? placeholderFormat,
        IReadOnlyList<Architecture>? architectures)
    {
        private readonly Dictionary<string, ArchitectureModule> _modules = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureLayer> _layers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureComponentType> _componentTypes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureComponent> _components = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureBoundary> _boundaries = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureBoundaryBinding> _bindings = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureCapabilityType> _capabilityTypes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureCapabilitySlot> _slots = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ArchitectureCapability> _capabilities = new(StringComparer.Ordinal);
        private readonly Dictionary<string, BoundaryEntity> _boundariesById =
            boundaries.Boundaries.ToDictionary(boundary => boundary.Id, StringComparer.Ordinal);

        public ArchitectureModule MapModule(Module module)
        {
            var key = ModuleKey(module.Id);
            if (_modules.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureModule(
                key, module.Id, module.Name, module.ArchitectureId, module.RootPath.Value);
            _modules.Add(key, dto);
            dto.Boundaries = module.BoundaryBindings
                .Select(binding => MapBoundaryBinding(module, binding)).ToArray();
            dto.Layers = module.Layers.Select(layer => MapLayer(module, layer)).ToArray();
            dto.CapabilityTypes = module.CapabilityTypes
                .Select(capabilityType => MapCapabilityType(module, capabilityType)).ToArray();
            return dto;
        }

        public ArchitectureDefinition MapArchitecture(Architecture architecture)
        {
            // A module view over the architecture gives the shared mapping its stable keys;
            // it carries no components, so the definition projects structure only.
            var module = new Module(architecture.Id, architecture.Name, architecture);
            var dto = new ArchitectureDefinition(
                $"@ARCHITECTURES/{architecture.Id}", architecture.Id, architecture.Name);
            dto.Layers = architecture.Layers.Select(layer => MapLayer(module, layer)).ToArray();
            dto.CapabilityTypes = architecture.CapabilityTypes
                .Select(capabilityType => MapCapabilityType(module, capabilityType)).ToArray();
            return dto;
        }

        private ArchitectureLayer MapLayer(Module module, Layer layer)
        {
            var key = LayerKey(module.Id, layer.Id);
            if (_layers.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureLayer(key, layer.Id, layer.Name, layer.Kind.ToWire());
            _layers.Add(key, dto);
            dto.Dependencies = layer.Dependencies
                .Select(id => module.Layers.SingleOrDefault(candidate => candidate.Id == id))
                .Where(dependency => dependency is not null)
                .Select(dependency => MapLayer(module, dependency!))
                .ToArray();
            dto.ComponentTypes = layer.ComponentTypes
                .Select(componentType => MapComponentType(module, layer, componentType)).ToArray();
            return dto;
        }

        private ArchitectureComponentType MapComponentType(
            Module module,
            Layer layer,
            ComponentType componentType)
        {
            var key = ComponentTypeIdentityKey(module.Id, layer.Id, componentType.Id);
            if (_componentTypes.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureComponentType(
                key,
                componentType.Id,
                componentType.Name,
                componentType.Kind,
                componentType.FilePathTemplate,
                componentType.IsIncomplete,
                componentType.RequiresTemplate,
                componentType.EffectiveCardinality(
                    module.GetComponentTypeHierarchy(layer.Id, componentType.Id)).ToWire());
            _componentTypes.Add(key, dto);
            if (componentType.BaseComponentType is { } baseKey
                && TryFindComponentType(baseKey, out var baseModule, out var baseLayer, out var baseType))
            {
                dto.BaseComponentType = MapComponentType(baseModule!, baseLayer!, baseType!);
            }

            dto.Placeholders = componentType.Placeholders
                .Select(placeholder => MapPlaceholder(key, placeholder)).ToArray();
            dto.Components = componentType.Components
                .Select(component => MapComponent(module, layer, componentType, component)).ToArray();
            return dto;
        }

        private ArchitecturePlaceholder MapPlaceholder(string parentKey, ComponentPlaceholder placeholder)
        {
            var key = PlaceholderKey(parentKey, placeholder.Id);
            var dto = new ArchitecturePlaceholder(
                key, placeholder.Id, placeholder.Name, placeholder.Kind.ToWireValue(), placeholder.Many);
            dto.Fields = (placeholder.Fields ?? []).Select(field => MapPlaceholderField(key, field)).ToArray();
            return dto;
        }

        private ArchitecturePlaceholderField MapPlaceholderField(string parentKey, PlaceholderField field)
        {
            var key = FieldKey(parentKey, field.Id);
            var dto = new ArchitecturePlaceholderField(
                key, field.Id, field.Name, field.Kind.ToWireValue(), field.Required, field.Many);
            dto.Fields = (field.Fields ?? []).Select(nested => MapPlaceholderField(key, nested)).ToArray();
            return dto;
        }

        private ArchitectureComponent MapComponent(
            Module module,
            Layer layer,
            ComponentType componentType,
            Component component)
        {
            var key = ComponentKey(module.Id, layer.Id, componentType.Id, component.Id);
            if (_components.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureComponent(key, component.Id, component.Name);
            _components.Add(key, dto);
            if (component.SourceFile is not null)
            {
                dto.SourceFile = new ArchitectureSourceFile(
                    $"{key}/$source",
                    component.SourceFile.RelativePath,
                    component.SourceFile.Sha256);
            }

            var binding = module.FindBoundaryBinding(component.BoundaryBindingId);
            var target = _boundariesById.GetValueOrDefault(binding.TargetBoundaryId);
            dto.BoundaryBinding = MapBoundaryBinding(module, binding);
            dto.Boundary = target is null ? null : MapBoundary(target);
            dto.PlaceholderValues = component.PlaceholderValues.Select(value =>
                new ArchitecturePlaceholderValue(
                    PlaceholderValueKey(key, value.Id), value.Id, value.Sha256)).ToArray();
            return dto;
        }

        public ArchitectureBoundary MapBoundary(BoundaryEntity boundary)
        {
            var key = BoundaryKey(boundary.Id);
            if (_boundaries.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureBoundary(
                key, boundary.Id, boundary.Name, boundary.ParentBoundaryId);
            _boundaries.Add(key, dto);
            dto.Dependencies = boundary.Dependencies
                .Select(id => _boundariesById.GetValueOrDefault(id))
                .Where(dependency => dependency is not null)
                .Select(dependency => MapBoundary(dependency!))
                .ToArray();
            return dto;
        }

        private ArchitectureBoundaryBinding MapBoundaryBinding(
            Module module,
            BoundaryBinding binding)
        {
            var key = BoundaryBindingKey(module.Id, binding.Id);
            if (_bindings.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureBoundaryBinding(
                key, binding.Id, binding.Name, binding.TargetBoundaryId);
            _bindings.Add(key, dto);
            var target = _boundariesById.GetValueOrDefault(binding.TargetBoundaryId);
            dto.Target = target is null ? null : MapBoundary(target);
            return dto;
        }

        private ArchitectureCapabilityType MapCapabilityType(Module module, CapabilityType capabilityType)
        {
            var key = CapabilityTypeKey(module.Id, capabilityType.Id);
            if (_capabilityTypes.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureCapabilityType(
                key, capabilityType.Id, capabilityType.Name, capabilityType.Cardinality.ToWire());
            _capabilityTypes.Add(key, dto);
            dto.Slots = capabilityType.Slots
                .Select(slot => MapCapabilitySlot(module, capabilityType, slot)).ToArray();
            dto.Capabilities = capabilityType.Capabilities
                .Select(capability => MapCapability(module, capabilityType, capability)).ToArray();
            return dto;
        }

        private ArchitectureCapabilitySlot MapCapabilitySlot(
            Module module,
            CapabilityType capabilityType,
            CapabilitySlot slot)
        {
            var key = SlotKey(module.Id, capabilityType.Id, slot.Id);
            if (_slots.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureCapabilitySlot(key, slot.Id, slot.Optional);
            _slots.Add(key, dto);
            dto.PlaceholderValues = slot.PlaceholderValues
                .Select(value => MapCapabilitySlotPlaceholderValue(
                    module, capabilityType, slot, value))
                .ToArray();
            if (ComponentTypeKey.TryParse(slot.ComponentTypeId, out var typeKey)
                && typeKey is not null
                && TryFindComponentType(typeKey, out var targetModule, out var targetLayer, out var targetType))
            {
                dto.ComponentType = MapComponentType(targetModule!, targetLayer!, targetType!);
            }

            return dto;
        }

        private ArchitectureCapabilitySlotPlaceholderValue MapCapabilitySlotPlaceholderValue(
            Module module,
            CapabilityType capabilityType,
            CapabilitySlot slot,
            CapabilitySlotPlaceholderValue value)
        {
            var slotKey = SlotKey(module.Id, capabilityType.Id, slot.Id);
            var key = $"{slotKey}/@PLACEHOLDERVALUES/{value.Id}";
            var content = string.Empty;
            if (placeholderValues is not null && placeholderFormat is not null
                && ComponentTypeKey.TryParse(slot.ComponentTypeId, out var typeKey)
                && typeKey is not null
                && TryFindComponentType(
                    typeKey, out var targetModule, out var targetLayer, out var targetType))
            {
                var hierarchy = targetModule!.GetComponentTypeHierarchy(targetLayer!.Id, targetType!.Id);
                var placeholder = targetType.EffectivePlaceholders(hierarchy)
                    .SingleOrDefault(item => item.Id == value.Id);
                if (placeholder is not null)
                {
                    try
                    {
                        var asset = placeholderValues.Read(
                            Codewise.Model.ArchitectureModel.PlaceholderValueKey.Create(
                                module.ArchitectureId, capabilityType.Id, slot.Id, value.Id),
                            placeholder);
                        if (asset is not null
                            && string.Equals(asset.Sha256, value.Sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            content = placeholderFormat.Format(asset.Value, placeholder);
                        }
                    }
                    catch (Exception exception) when (
                        exception is InvalidOperationException
                            or KeyNotFoundException
                            or IOException)
                    {
                        // A missing or unreadable asset stays visible through its id and hash.
                    }
                }
            }

            return new ArchitectureCapabilitySlotPlaceholderValue(key, value.Id, content);
        }

        private ArchitectureCapability MapCapability(
            Module module,
            CapabilityType capabilityType,
            Capability capability)
        {
            var key = CapabilityKey(module.Id, capabilityType.Id, capability.Id);
            if (_capabilities.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var dto = new ArchitectureCapability(key, capability.Id, capability.Name);
            _capabilities.Add(key, dto);
            dto.Components = capability.Components
                .Select(item => MapCapabilityComponent(module, capabilityType, capability, item))
                .ToArray();
            return dto;
        }

        private ArchitectureCapabilityComponent MapCapabilityComponent(
            Module module,
            CapabilityType capabilityType,
            Capability capability,
            CapabilityComponent item)
        {
            var capabilityKey = CapabilityKey(module.Id, capabilityType.Id, capability.Id);
            var key = $"{capabilityKey}/@COMPONENTS/{item.SlotId}";
            var slot = capabilityType.Slots.SingleOrDefault(candidate => candidate.Id == item.SlotId);
            var componentName = item.ComponentId;
            ArchitectureComponent? mappedComponent = null;
            ArchitectureLayer? mappedLayer = null;
            ArchitectureBoundaryBinding? mappedBinding = null;
            ArchitectureBoundary? mappedBoundary = null;

            if (slot?.ComponentTypeId is not null
                && ComponentTypeKey.TryParse(slot.ComponentTypeId, out var slotType)
                && TryFindComponentType(
                    slotType!, out var targetModule, out var targetLayer, out var targetType))
            {
                try
                {
                    var component = targetType!.FindComponent(item.ComponentId);
                    componentName = component.Name;
                    mappedComponent = MapComponent(targetModule!, targetLayer!, targetType!, component);
                    mappedLayer = MapLayer(targetModule!, targetLayer!);
                    var binding = targetModule!.FindBoundaryBinding(component.BoundaryBindingId);
                    mappedBinding = MapBoundaryBinding(targetModule, binding);
                    var target = _boundariesById.GetValueOrDefault(binding.TargetBoundaryId);
                    mappedBoundary = target is null ? null : MapBoundary(target);
                }
                catch (KeyNotFoundException)
                {
                    // A dangling component reference stays visible for diagnosis.
                }
            }

            return new ArchitectureCapabilityComponent(
                key,
                item.SlotId,
                item.ComponentId,
                item.LayerId,
                item.BoundaryId,
                componentName)
            {
                Component = mappedComponent,
                Slot = slot is null ? null : MapCapabilitySlot(module, capabilityType, slot),
                Layer = mappedLayer,
                BoundaryBinding = mappedBinding,
                Boundary = mappedBoundary
            };
        }

        private bool TryFindComponentType(
            ComponentTypeKey key,
            out Module? module,
            out Layer? layer,
            out ComponentType? componentType)
        {
            module = modules.FirstOrDefault(item => item.ArchitectureId == key.ArchitectureId)
                ?? modules.FirstOrDefault(item => item.Id == key.ArchitectureId);
            if (module is null && architectures is not null)
            {
                var architecture = architectures.FirstOrDefault(item => item.Id == key.ArchitectureId);
                if (architecture is not null)
                {
                    module = new Module(architecture.Id, architecture.Name, architecture);
                }
            }

            layer = module?.Layers.SingleOrDefault(item => item.Id == key.LayerId);
            componentType = layer?.ComponentTypes.SingleOrDefault(item => item.Id == key.ComponentTypeId);
            return module is not null && layer is not null && componentType is not null;
        }
    }

    private static string ModuleKey(string moduleId) => $"@MODULES/{moduleId}";

    private static string LayerKey(string moduleId, string layerId) =>
        $"{ModuleKey(moduleId)}/@LAYERS/{layerId}";

    private static string ComponentTypeIdentityKey(string moduleId, string layerId, string componentTypeId) =>
        $"{LayerKey(moduleId, layerId)}/@COMPONENTTYPES/{componentTypeId}";

    private static string PlaceholderKey(string componentTypeKey, string placeholderId) =>
        $"{componentTypeKey}/@PLACEHOLDERS/{placeholderId}";

    private static string FieldKey(string parentKey, string fieldId) =>
        $"{parentKey}/@FIELDS/{fieldId}";

    private static string ComponentKey(string moduleId, string layerId, string componentTypeId, string componentId) =>
        $"{ComponentTypeIdentityKey(moduleId, layerId, componentTypeId)}/@COMPONENTS/{componentId}";

    private static string BoundaryKey(string boundaryId) =>
        $"@BOUNDARIES/{boundaryId}";

    private static string BoundaryBindingKey(string moduleId, string bindingId) =>
        $"{ModuleKey(moduleId)}/@BOUNDARIES/{bindingId}";

    private static string CapabilityTypeKey(string moduleId, string capabilityTypeId) =>
        $"{ModuleKey(moduleId)}/@CAPABILITYTYPES/{capabilityTypeId}";

    private static string SlotKey(string moduleId, string capabilityTypeId, string slotId) =>
        $"{CapabilityTypeKey(moduleId, capabilityTypeId)}/@SLOTS/{slotId}";

    private static string CapabilityKey(string moduleId, string capabilityTypeId, string capabilityId) =>
        $"{CapabilityTypeKey(moduleId, capabilityTypeId)}/@CAPABILITIES/{capabilityId}";

    private static string PlaceholderValueKey(string componentKey, string valueId) =>
        $"{componentKey}/@PLACEHOLDERVALUES/{valueId}";
}

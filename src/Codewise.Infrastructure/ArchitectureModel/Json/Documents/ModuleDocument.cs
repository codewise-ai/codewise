using System.Text.Json.Serialization;

namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The persisted representation of a <see cref="Module"/>: its identity, the architecture it
/// points at, and the components and capabilities that live in the module. Layers and
/// component types are stored with the architecture, not here.
/// </summary>
public sealed class ModuleDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? ArchitectureId { get; init; }
    public string? RootPath { get; init; }

    public List<BoundaryBindingDocument> Boundaries { get; init; } = [];
    public List<ModuleComponentDocument> Components { get; init; } = [];
    public List<ModuleCapabilityDocument> Capabilities { get; init; } = [];

    /// <summary>
    /// Schema v2 stored the structure inside the module. Kept so an existing model still
    /// deserializes; the store migrates it into a standalone architecture on first load.
    /// </summary>
    public List<LayerDocument>? Layers { get; init; }

    public List<CapabilityTypeDocument>? CapabilityTypes { get; init; }

    /// <summary>True when this module was stored before the architecture split.</summary>
    [JsonIgnore]
    public bool IsLegacy => string.IsNullOrWhiteSpace(ArchitectureId);

    [JsonIgnore]
    public string EffectiveArchitectureId => ArchitectureId ?? Id;

    /// <summary>Builds the standalone architecture a legacy (schema v2) module carried.</summary>
    public Architecture ExtractLegacyArchitecture()
    {
        var architecture = new Architecture(EffectiveArchitectureId, Name);
        foreach (var layerDocument in Layers ?? [])
        {
            architecture.AddLayer(layerDocument.ToDomain());
        }

        foreach (var capabilityTypeDocument in CapabilityTypes ?? [])
        {
            architecture.RestoreCapabilityType(capabilityTypeDocument.ToDomain());
        }

        return architecture;
    }

    public Module ToDomain(IReadOnlyDictionary<string, Architecture> architectures)
    {
        ArgumentNullException.ThrowIfNull(architectures);
        if (!architectures.TryGetValue(EffectiveArchitectureId, out var architecture))
        {
            throw new KeyNotFoundException(
                $"Architecture '{EffectiveArchitectureId}' for module '{Id}' was not found.");
        }

        return ToDomain(architecture);
    }

    public Module ToDomain(Architecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        var module = new Module(Id, Name, architecture, ModuleRootPath.Create(RootPath));
        foreach (var binding in Boundaries)
        {
            module.RestoreBoundaryBinding(binding.Id, binding.Name, binding.TargetBoundaryId);
        }

        foreach (var component in Components)
        {
            module.RestoreComponent(component.LayerId, component.ComponentTypeId, component.ToDomain());
        }

        foreach (var capability in Capabilities)
        {
            module.RestoreCapability(
                capability.CapabilityTypeId, capability.ToDomain(module));
        }

        return module;
    }

    public static ModuleDocument FromDomain(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return new ModuleDocument
        {
            Id = module.Id,
            Name = module.Name,
            ArchitectureId = module.ArchitectureId,
            RootPath = module.RootPath.Value,
            Boundaries = module.BoundaryBindings
                .Select(binding => new BoundaryBindingDocument
                {
                    Id = binding.Id,
                    Name = binding.Name,
                    TargetBoundaryId = binding.TargetBoundaryId
                })
                .ToList(),
            Components = module.Layers
                .SelectMany(layer => layer.ComponentTypes
                    .SelectMany(type => type.Components
                        .Select(component => ModuleComponentDocument.FromDomain(layer.Id, type.Id, component))))
                .ToList(),
            Capabilities = module.CapabilityTypes
                .SelectMany(type => type.Capabilities
                    .Select(capability => ModuleCapabilityDocument.FromDomain(type.Id, capability)))
                .ToList()
        };
    }
}

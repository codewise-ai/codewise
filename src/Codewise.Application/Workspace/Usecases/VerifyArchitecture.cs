using Codewise.Application.Shared.Ports;
using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.Workspace.Usecases;

public sealed record VerifyArchitectureRequest(string? SourceDirectory, string StartingDirectory);

/// <summary>
/// Proves the workspace is usable: the configuration loads, the persisted architecture
/// model deserializes and passes domain validation, and capability-type slot forced
/// placeholder values resolve to stored assets with the hashes recorded in the model.
/// It never creates a workspace.
/// </summary>
public sealed class VerifyArchitecture(
    IProjectLayout layout,
    ICodewiseConfigurationStore configurations,
    IArchitectureModelStore models,
    IPlaceholderValueStoreFactory? placeholderValueStores = null)
{
    public void Execute(VerifyArchitectureRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sourcePath = request.SourceDirectory is null
            ? layout.FindConfigurationDirectory(request.StartingDirectory)
            : Path.GetFullPath(request.SourceDirectory);
        var configuration = configurations.Read(sourcePath);
        var dataDirectory = Path.GetFullPath(Path.Combine(sourcePath, configuration.CodewiseDirectory));
        var modules = models.Open(dataDirectory).Load();
        if (placeholderValueStores is not null)
        {
            ValidateSlotPlaceholderValues(
                modules,
                placeholderValueStores.Create(
                    Path.Combine(dataDirectory, "specifications"),
                    dataDirectory));
        }
    }

    private static void ValidateSlotPlaceholderValues(
        IReadOnlyList<Module> modules,
        IPlaceholderValueStore store)
    {
        var architectures = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in modules)
        {
            if (!architectures.Add(module.ArchitectureId))
            {
                continue;
            }

            foreach (var capabilityType in module.CapabilityTypes)
            {
                foreach (var slot in capabilityType.Slots)
                {
                    if (slot.PlaceholderValues.Count == 0)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(slot.ComponentTypeId))
                    {
                        throw new InvalidOperationException(
                            $"Capability type '{capabilityType.Id}' slot '{slot.Id}' forces placeholder "
                            + "values without declaring the required component type.");
                    }

                    var typeKey = ComponentTypeKey.Parse(
                        slot.ComponentTypeId, nameof(slot.ComponentTypeId));
                    var hierarchy = module.GetComponentTypeHierarchy(
                        typeKey.LayerId, typeKey.ComponentTypeId);
                    var declared = hierarchy[0].EffectivePlaceholders(hierarchy)
                        .ToDictionary(placeholder => placeholder.Id, StringComparer.Ordinal);
                    foreach (var forced in slot.PlaceholderValues)
                    {
                        if (!declared.TryGetValue(forced.Id, out var placeholder))
                        {
                            throw new InvalidOperationException(
                                $"Capability type '{capabilityType.Id}' slot '{slot.Id}' forces placeholder "
                                + $"'{forced.Id}', but component type '{slot.ComponentTypeId}' does not declare it.");
                        }

                        var key = PlaceholderValueKey.Create(
                            module.ArchitectureId,
                            capabilityType.Id,
                            slot.Id,
                            forced.Id);
                        var asset = store.Read(key, placeholder)
                            ?? throw new InvalidOperationException(
                                $"Capability type '{capabilityType.Id}' slot '{slot.Id}' forces placeholder "
                                + $"'{forced.Id}', but its stored value is missing.");
                        if (!string.Equals(asset.Sha256, forced.Sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(
                                $"Capability type '{capabilityType.Id}' slot '{slot.Id}' forces placeholder "
                                + $"'{forced.Id}', but its stored value hash does not match the model.");
                        }
                    }
                }
            }
        }
    }
}

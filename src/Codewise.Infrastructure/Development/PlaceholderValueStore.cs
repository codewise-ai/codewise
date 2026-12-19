using Codewise.Application.Shared.Ports;

using Codewise.Infrastructure.Shared;

namespace Codewise.Infrastructure.Development;

/// <summary>
/// Shared placeholder-value storage for components and capability slots. Each owner kind
/// resolves to its own conventional directory, while the JSON/document engine, file
/// sidecars and hashing stay identical.
/// </summary>
public sealed class PlaceholderValueStore : IPlaceholderValueStore
{
    private readonly PlaceholderValueDocumentStore _componentDocuments;
    private readonly PlaceholderValueDocumentStore _architectureDocuments;

    public PlaceholderValueStore(string specificationsDirectory, string? dataDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specificationsDirectory);
        var specificationsRoot = Path.GetFullPath(specificationsDirectory);
        var dataRoot = string.IsNullOrWhiteSpace(dataDirectory)
            ? Path.GetDirectoryName(specificationsRoot) ?? specificationsRoot
            : Path.GetFullPath(dataDirectory);
        _componentDocuments = new PlaceholderValueDocumentStore(new AssetFileStore(specificationsRoot));
        _architectureDocuments = new PlaceholderValueDocumentStore(new AssetFileStore(dataRoot));
    }

    public PlaceholderValueAsset? Read(
        PlaceholderValueKey key,
        ComponentPlaceholder? placeholder)
    {
        var location = Locate(key);
        return location.Documents.Read(location.Directory, key.PlaceholderId, placeholder);
    }

    public PlaceholderValueAsset Save(
        PlaceholderValueKey key,
        ComponentPlaceholder placeholder,
        object? value,
        string? expectedSha256 = null)
    {
        var location = Locate(key);
        return location.Documents.Save(
            location.Directory,
            key.PlaceholderId,
            placeholder,
            value,
            expectedSha256);
    }

    public void Delete(PlaceholderValueKey key)
    {
        var location = Locate(key);
        location.Documents.Delete(location.Directory, key.PlaceholderId);
    }

    private (PlaceholderValueDocumentStore Documents, string Directory) Locate(
        PlaceholderValueKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.Owner switch
        {
            PlaceholderValueOwner.ComponentOwner component => (
                _componentDocuments,
                ComponentDirectory(component)),
            PlaceholderValueOwner.CapabilitySlotOwner slot => (
                _architectureDocuments,
                CapabilitySlotDirectory(slot)),
            PlaceholderValueOwner.RecipeComponentOwner recipe => (
                _architectureDocuments,
                RecipeComponentDirectory(recipe)),
            _ => throw new InvalidOperationException(
                $"Placeholder value '{key.PlaceholderId}' has an unsupported owner.")
        };
    }

    private static string ComponentDirectory(PlaceholderValueOwner.ComponentOwner owner) =>
        Path.Combine(
                "modules",
                Escape(owner.ComponentType.ArchitectureId),
                "layers",
                Escape(owner.Component.LayerId),
                "componenttypes",
                Escape(owner.ComponentType.ComponentTypeId),
                "components",
                Escape(owner.Component.ComponentId),
                "placeholdervalues")
            .Replace('\\', '/');

    private static string CapabilitySlotDirectory(PlaceholderValueOwner.CapabilitySlotOwner owner) =>
        Path.Combine(
                "architectures",
                Escape(owner.ArchitectureId),
                "capability-types",
                Escape(owner.CapabilityTypeId),
                "slots",
                Escape(owner.SlotId),
                "placeholdervalues")
            .Replace('\\', '/');

    private static string RecipeComponentDirectory(PlaceholderValueOwner.RecipeComponentOwner owner) =>
        Path.Combine(
                "recipes",
                Escape(owner.RecipeId),
                "modules",
                Escape(owner.ModuleId),
                "boundaries",
                Escape(owner.BoundaryId),
                "components",
                Escape(owner.Placement),
                Escape(owner.ComponentId),
                "placeholdervalues")
            .Replace('\\', '/');

    private static string Escape(string value) => Uri.EscapeDataString(value);
}

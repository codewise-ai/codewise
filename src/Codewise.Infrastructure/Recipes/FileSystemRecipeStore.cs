using System.Text.Json;
using System.Text.Json.Serialization;

using Codewise.Application.Workspace.Ports;
using Codewise.Infrastructure.Shared;

namespace Codewise.Infrastructure.Recipes;

/// <summary>
/// Workspace-level file storage for recipes: one JSON document per recipe under
/// <c>recipes/{recipeId}.json</c>. Placeholder values live in the shared placeholder store;
/// specifications use the unified specification store keyed by <c>@RECIPES/{recipeId}</c>.
/// </summary>
public sealed class FileSystemRecipeStore : IRecipeStore
{
    private const string RecipesDirectoryName = "recipes";
    private const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly AssetFileStore _files;

    public FileSystemRecipeStore(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        _files = new AssetFileStore(dataDirectory);
    }

    public IReadOnlyList<Recipe> List(string? query = null)
    {
        var directory = _files.ResolvePath(RecipesDirectoryName);
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var recipes = new List<Recipe>();
        foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
        {
            var recipeId = Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrWhiteSpace(recipeId) || !IdentifierSegment.TryCreate(recipeId, out _))
            {
                continue;
            }

            Recipe? recipe;
            try
            {
                recipe = ReadRecipe(recipeId);
            }
            catch (Exception exception) when (
                exception is IOException or InvalidOperationException or ArgumentException or JsonException)
            {
                // One malformed recipe document must not hide the rest of the catalog.
                continue;
            }

            if (recipe is not null && Matches(recipe, query))
            {
                recipes.Add(recipe);
            }
        }

        return recipes;
    }

    public Recipe? Find(string recipeId)
    {
        var id = IdentifierSegment.Create(recipeId, nameof(recipeId)).Value;
        return ReadRecipe(id);
    }

    public void Save(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var document = RecipeDocument.FromDomain(recipe);
        _files.Overwrite(
            RecipePath(recipe.Id),
            JsonSerializer.Serialize(document, SerializerOptions),
            $"recipe '{recipe.Id}'");
    }

    private Recipe? ReadRecipe(string recipeId)
    {
        var path = RecipePath(recipeId);
        if (!_files.Exists(path))
        {
            return null;
        }

        var stored = _files.Read(path, $"recipe '{recipeId}'");
        RecipeDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<RecipeDocument>(stored.Content, SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Recipe '{recipeId}' is not valid JSON: {exception.Message}", exception);
        }

        if (document is null)
        {
            throw new InvalidOperationException($"Recipe '{recipeId}' is empty.");
        }

        if (document.SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Recipe '{recipeId}' uses schema version {document.SchemaVersion}; expected {CurrentSchemaVersion}.");
        }

        return document.ToDomain(recipeId);
    }

    private static bool Matches(Recipe recipe, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var term = query.Trim();
        return recipe.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
            || recipe.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
            || recipe.Capabilities.Any(capability =>
                capability.Module.Contains(term, StringComparison.OrdinalIgnoreCase)
                || capability.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
                || capability.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || capability.CapabilityTypeId.Contains(term, StringComparison.OrdinalIgnoreCase)
                || capability.Components.Any(component =>
                    component.ComponentId.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || component.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || component.BoundaryId.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (component.SlotId?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (component.LayerId?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)));
    }

    private static string RecipePath(string recipeId) =>
        $"{RecipesDirectoryName}/{IdentifierSegment.Create(recipeId, nameof(recipeId)).Value}.json";

    private sealed class RecipeDocument
    {
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string? Name { get; set; }
        public string State { get; set; } = "pending";
        public List<RecipeCapabilityDocument> Capabilities { get; set; } = [];

        public Recipe ToDomain(string recipeId)
        {
            var capabilities = (Capabilities ?? [])
                .Select(capability => capability.ToDomain())
                .ToArray();
            return new Recipe(recipeId, RecipeWire.ParseState(State), capabilities, Name);
        }

        public static RecipeDocument FromDomain(Recipe recipe) => new()
        {
            SchemaVersion = CurrentSchemaVersion,
            Name = string.Equals(recipe.Name, recipe.Id, StringComparison.Ordinal) ? null : recipe.Name,
            State = RecipeWire.ToWire(recipe.State),
            Capabilities = recipe.Capabilities.Select(RecipeCapabilityDocument.FromDomain).ToList()
        };
    }

    private sealed class RecipeCapabilityDocument
    {
        public string Module { get; set; } = string.Empty;
        public string Action { get; set; } = "add";
        public string Id { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string CapabilityTypeId { get; set; } = string.Empty;
        public List<RecipeComponentDocument> Components { get; set; } = [];

        public RecipeCapability ToDomain() =>
            new(
                Module,
                RecipeWire.ParseAction(Action),
                Id,
                CapabilityTypeId,
                Name,
                (Components ?? []).Select(component => component.ToDomain()).ToArray());

        public static RecipeCapabilityDocument FromDomain(RecipeCapability capability) => new()
        {
            Module = capability.Module,
            Action = RecipeWire.ToWire(capability.Action),
            Id = capability.Id,
            Name = string.Equals(capability.Name, capability.Id, StringComparison.Ordinal) ? null : capability.Name,
            CapabilityTypeId = capability.CapabilityTypeId,
            Components = capability.Components.Select(RecipeComponentDocument.FromDomain).ToList()
        };
    }

    private sealed class RecipeComponentDocument
    {
        public string Action { get; set; } = "add";
        public string ComponentId { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string BoundaryId { get; set; } = string.Empty;
        public string? SlotId { get; set; }
        public string? LayerId { get; set; }
        public string? ComponentTypeId { get; set; }
        public List<PlaceholderValueDocument>? PlaceholderValues { get; set; }

        public RecipeComponent ToDomain() =>
            new(
                ComponentId,
                RecipeWire.ParseAction(Action),
                BoundaryId,
                SlotId,
                LayerId,
                ComponentTypeId,
                Name,
                (PlaceholderValues ?? [])
                    .Select(value => new PlaceholderValue(value.Id, value.Sha256))
                    .ToArray());

        public static RecipeComponentDocument FromDomain(RecipeComponent component) => new()
        {
            Action = RecipeWire.ToWire(component.Action),
            ComponentId = component.ComponentId,
            Name = string.Equals(component.Name, component.ComponentId, StringComparison.Ordinal) ? null : component.Name,
            BoundaryId = component.BoundaryId,
            SlotId = component.SlotId,
            LayerId = component.LayerId,
            ComponentTypeId = component.ComponentTypeId,
            PlaceholderValues = component.PlaceholderValues.Count == 0
                ? null
                : component.PlaceholderValues
                    .Select(value => new PlaceholderValueDocument { Id = value.Id, Sha256 = value.Sha256 })
                    .ToList()
        };
    }

    private sealed class PlaceholderValueDocument
    {
        public string Id { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
    }
}

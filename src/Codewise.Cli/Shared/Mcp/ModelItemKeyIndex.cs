using System.Collections;
using System.Reflection;
using Codewise.Application.ReadModel.Contracts;
using Codewise.Application.ReadModel.Usecases;
using Codewise.Application.Workspace.Ports;
using Codewise.Model.ArchitectureModel;

namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// Answers whether a model key identifies an item, using the same keys the read model exposes
/// through query_model. Recipe keys are not part of the architecture read model and are
/// resolved through the recipe store instead.
/// </summary>
internal static class ModelItemKeyIndex
{
    private const string RecipeKeyPrefix = "@RECIPES/";

    public static bool Contains(string key, GetArchitectureModel model, IRecipeStore recipes)
    {
        if (key.StartsWith(RecipeKeyPrefix, StringComparison.Ordinal))
        {
            var recipeId = key[RecipeKeyPrefix.Length..];
            return recipeId.Length > 0
                && !recipeId.Contains('/')
                && recipes.Find(recipeId) is not null;
        }

        var root = model.Execute(new ArchitectureReadModelRequest(
            ModuleIds: [null],
            BoundaryIds: [null],
            ArchitectureIds: [null]));
        var keys = new HashSet<string>(StringComparer.Ordinal);
        Collect(root, keys, new HashSet<object>(ReferenceEqualityComparer.Instance));
        return keys.Contains(key);
    }

    private static void Collect(object? item, HashSet<string> keys, HashSet<object> visited)
    {
        if (item is null || !visited.Add(item))
        {
            return;
        }

        if (item is ArchitectureModelItem modelItem)
        {
            keys.Add(modelItem.Key);
        }

        if (item is IEnumerable sequence)
        {
            foreach (var element in sequence)
            {
                Collect(element, keys, visited);
            }

            return;
        }

        foreach (var property in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var value = property.GetValue(item);
            if (value is ArchitectureModelItem or IEnumerable and not string)
            {
                Collect(value, keys, visited);
            }
        }
    }
}

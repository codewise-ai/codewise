using System.ComponentModel;
using Codewise.Application.ReadModel.Usecases;
using Codewise.Application.Shared.Contracts;
using Codewise.Application.Shared.Usecases;
using Codewise.Application.Workspace.Ports;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// Read-only MCP access to model item specification sidecars by their stable model key.
/// One generic tool covers every model item; missing keys and missing sidecars are
/// reported as distinct tool errors.
/// </summary>
[McpServerToolType]
public sealed class SpecificationReadTools
{
    [McpServerTool, Description(
        "Reads the Markdown specification of any model item by its stable model key: the key field returned by query_model, or a recipe's SpecificationKey. "
        + "Returns the content and its sha256. Fails with a tool error when the key does not identify a model item or when no specification is registered for it.")]
    public static SpecificationAsset ReadSpecification(
        [Description("Stable model key, e.g. @MODULES/...")] string key,
        GetSpecification query,
        GetArchitectureModel model,
        IRecipeStore recipes)
    {
        if (string.IsNullOrWhiteSpace(key) || !ModelItemKeyIndex.Contains(key, model, recipes))
        {
            throw new McpException(
                $"'{key}' is not a valid model key. Use the key field returned by query_model or a recipe's SpecificationKey.");
        }

        var result = query.Execute(new GetSpecificationRequest(key));
        if (!result.IsSuccess)
        {
            throw new McpException(result.Error!.Message);
        }

        return result.Value
            ?? throw new McpException(
                $"No specification is registered for '{key}'. Create it with write_specification.");
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using HotChocolate;
using HotChocolate.Execution;

namespace Codewise.Cli.ReadModel.Contracts;

/// <summary>
/// Executes read-only model queries against the HotChocolate request executor and returns a
/// compact <c>{ data, errors }</c> JSON envelope: data holds the projected model, errors holds
/// message strings. This envelope is the response shape of the /api/architecture endpoint and
/// the MCP model query tool.
/// </summary>
public sealed class GraphQlModelQueryExecutor(IRequestExecutorProvider executorProvider) : IModelQuery
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    public async Task<string> ExecuteAsync(string query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var executor = await executorProvider.GetExecutorAsync(ISchemaDefinition.DefaultName, cancellationToken);
        await using var result = await executor.ExecuteAsync(
            OperationRequestBuilder.New()
                .SetDocument(query)
                .AllowIntrospection()
                .Build(),
            cancellationToken);
        return Format(result);
    }

    private static string Format(IExecutionResult result)
    {
        var document = JsonNode.Parse(result.ToJson(withIndentations: true))!.AsObject();
        var envelope = new JsonObject();
        if (document["errors"] is { } errorNodes)
        {
            envelope["errors"] = new JsonArray(errorNodes.AsArray()
                .Select(error => JsonValue.Create(
                    error?["message"]?.GetValue<string>() ?? "The model query failed without a message."))
                .ToArray());
        }
        else
        {
            envelope["data"] = document["data"]?.DeepClone();
        }

        return JsonSerializer.Serialize(envelope, SerializerOptions);
    }
}

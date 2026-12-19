namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// Maps the shared specification read use case to the asset shape the MCP tools return.
/// </summary>
internal static class SpecificationAssetReader
{
    public static SpecificationAsset? Read(GetSpecification query, string key)
    {
        var result = query.Execute(new GetSpecificationRequest(key));
        return result.IsSuccess
            ? result.Value
            : throw new KeyNotFoundException(result.Error!.Message);
    }
}

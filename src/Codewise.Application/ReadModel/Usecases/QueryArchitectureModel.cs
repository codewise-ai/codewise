
namespace Codewise.Application.ReadModel.Usecases;

public sealed record QueryArchitectureModelRequest(string Query);

/// <summary>
/// Runs a read-only GraphQL query over the architecture read model. The query text is the use-case
/// input; the query technology is an outbound port so the application never references it.
/// </summary>
public sealed class QueryArchitectureModel(IModelQuery modelQuery)
{
    public Task<string> Execute(
        QueryArchitectureModelRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return modelQuery.ExecuteAsync(request.Query, cancellationToken);
    }
}

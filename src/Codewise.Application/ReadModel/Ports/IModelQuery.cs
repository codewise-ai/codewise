
namespace Codewise.Application.ReadModel.Ports;

/// <summary>
/// Executes a read-only model query and returns the compact <c>{ data, errors }</c> JSON envelope.
/// The application owns the query use case; the delivery layer supplies the GraphQL adapter.
/// </summary>
public interface IModelQuery
{
    Task<string> ExecuteAsync(string query, CancellationToken cancellationToken = default);
}

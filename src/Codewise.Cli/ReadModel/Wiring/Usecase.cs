using Codewise.Cli.ReadModel.Contracts;

using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.ReadModel.Wiring;

/// <summary>
/// Registers the architecture read model, the model-query use case, and the GraphQL adapter and
/// schema that serve the /api/architecture endpoint, the /graphql endpoint, and the MCP model
/// query tool.
/// </summary>
internal static class ArchitectureQueryUsecases
{
    public static IServiceCollection AddArchitectureQuery(this IServiceCollection services)
    {
        services.AddSingleton<GetArchitectureModel>();
        services.AddGraphQLServer().AddArchitectureModelQuery();
        services.AddSingleton<IModelQuery, GraphQlModelQueryExecutor>();
        services.AddSingleton<QueryArchitectureModel>();

        return services;
    }
}

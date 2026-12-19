using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

public sealed record BoundaryBindingCreateRequest(
    string BindingId,
    string Name,
    string TargetBoundaryId);

public sealed record BoundaryBindingUpdateRequest(
    string? NewBindingId,
    string Name,
    string TargetBoundaryId);

/// <summary>Maps the module-local boundary binding endpoints.</summary>
public static class BoundaryBindingEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/modules/{moduleId}/boundaries",
            (string moduleId, BoundaryBindingCreateRequest request, BindBoundary useCase) =>
                useCase.Execute(new(
                    moduleId,
                    request.BindingId,
                    request.Name,
                    request.TargetBoundaryId)));

        app.MapPut(
            "/api/modules/{moduleId}/boundaries/{bindingId}",
            (string moduleId, string bindingId,
                BoundaryBindingUpdateRequest request, UpdateBoundaryBinding useCase) =>
                useCase.Execute(new(
                    moduleId,
                    bindingId,
                    request.NewBindingId ?? bindingId,
                    request.Name,
                    request.TargetBoundaryId)));

        app.MapDelete(
            "/api/modules/{moduleId}/boundaries/{bindingId}",
            (string moduleId, string bindingId, UnbindBoundary useCase) =>
                useCase.Execute(new(moduleId, bindingId)));
    }
}

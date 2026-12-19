using Codewise.Application.Shared.Contracts;

using Microsoft.AspNetCore.Http;

namespace Codewise.Cli.Shared.Api;

/// <summary>
/// The standard minimal-API interception point for use case results: a returned application
/// result is translated to its HTTP response, an unexpected exception answers 500, and anything
/// that is not an application result passes through untouched.
/// </summary>
public sealed class ApplicationResultFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        object? outcome;
        try
        {
            outcome = await next(context);
        }
        catch (Exception)
        {
            return InternalError();
        }

        return outcome switch
        {
            ApplicationResult result => result.IsSuccess
                ? Results.Ok()
                : ToResult(result.Error!),
            IApplicationResult { IsSuccess: true } success => success.Value is null
                ? Results.NotFound()
                : Results.Ok(success.Value),
            IApplicationResult { IsSuccess: false } failure => ToResult(failure.Error!),
            _ => outcome
        };
    }

    /// <summary>Translates an application error to its HTTP response.</summary>
    private static IResult ToResult(ApplicationError error) =>
        Results.Json(
            new { error = error.Message, subject = error.Subject },
            statusCode: SubjectStatusCode(error.Subject));

    private static IResult InternalError() =>
        Results.Json(
            new { error = "Internal server error." },
            statusCode: StatusCodes.Status500InternalServerError);

    /// <summary>
    /// Subject convention: reserved subjects act as error codes — "notFound" answers 404 and
    /// "conflict" answers 409; every other subject is an invalid request and answers 400.
    /// </summary>
    private static int SubjectStatusCode(string subject) => subject.ToLowerInvariant() switch
    {
        "notfound" => StatusCodes.Status404NotFound,
        "conflict" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };
}

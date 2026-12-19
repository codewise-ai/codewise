namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeCheckIssue(
    string Path,
    string Severity,
    string Message);

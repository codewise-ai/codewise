namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeCheckResult(
    string RecipeId,
    bool IsValid,
    IReadOnlyList<RecipeCheckIssue> Issues,
    IReadOnlyList<RecipeCheckItem> Items);

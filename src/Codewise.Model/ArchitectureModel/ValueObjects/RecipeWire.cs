namespace Codewise.Model.ArchitectureModel;

/// <summary>Wire values shared by the persisted recipe document and the HTTP/MCP contracts.</summary>
public static class RecipeWire
{
    public static string ToWire(RecipeState state) => state switch
    {
        RecipeState.Pending => "pending",
        RecipeState.InProgress => "in-progress",
        RecipeState.Done => "done",
        _ => throw new InvalidOperationException($"Unknown recipe state '{state}'.")
    };

    public static RecipeState ParseState(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "pending" => RecipeState.Pending,
            "in-progress" or "inprogress" => RecipeState.InProgress,
            "done" => RecipeState.Done,
            _ => throw new InvalidOperationException(
                $"Recipe state '{value}' must be pending, in-progress or done.")
        };

    public static string ToWire(RecipeAction action) => action switch
    {
        RecipeAction.Add => "add",
        RecipeAction.Update => "update",
        RecipeAction.Remove => "remove",
        _ => throw new InvalidOperationException($"Unknown recipe action '{action}'.")
    };

    public static RecipeAction ParseAction(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "add" => RecipeAction.Add,
            "update" => RecipeAction.Update,
            "remove" => RecipeAction.Remove,
            _ => throw new InvalidOperationException(
                $"Recipe action '{value}' must be add, update or remove.")
        };
}

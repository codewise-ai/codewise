namespace Codewise.Application.Workspace.Contracts;

public sealed record RecipeCheckItem(
    string Module,
    string CapabilityTypeId,
    string CapabilityId,
    string? ComponentId,
    string Action,
    string Status,
    string Message);

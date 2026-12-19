using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.SystemDesign.Contracts;

public sealed record BoundaryBindingDetails(
    string ModuleId,
    string BindingId,
    string Name,
    string TargetBoundaryId);

internal static class BoundaryBindingDetailsMapper
{
    public static BoundaryBindingDetails ToDetails(string moduleId, BoundaryBinding binding) =>
        new(moduleId, binding.Id, binding.Name, binding.TargetBoundaryId);
}

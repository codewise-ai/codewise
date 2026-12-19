namespace Codewise.Application.ReadModel.Usecases;

public sealed record ArchitectureReadModelRequest(
    IReadOnlyList<string?> ModuleIds,
    IReadOnlyList<string?>? BoundaryIds = null,
    IReadOnlyList<string?>? ArchitectureIds = null);

public sealed class GetArchitectureModel(
    IModuleRepository modules,
    IBoundaryCatalogRepository boundaries,
    IArchitectureRepository? architectures = null,
    IPlaceholderValueStore? placeholderValues = null,
    IPlaceholderValueFormat? placeholderFormat = null)
{
    public ArchitectureRoot Execute(ArchitectureReadModelRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.ModuleIds);
        var boundaryIds = request.BoundaryIds ?? [];
        var architectureIds = request.ArchitectureIds ?? [];
        if (request.ModuleIds.Count == 0 && boundaryIds.Count == 0 && architectureIds.Count == 0)
        {
            return new ArchitectureRoot([], [], []);
        }

        IReadOnlyList<Architecture> definitions = architectureIds.Count == 0 || architectures is null
            ? []
            : architectures.Load();
        return ArchitectureReadModelMapper.Map(
            modules.Read(),
            boundaries.Read(),
            request,
            definitions,
            placeholderValues,
            placeholderFormat);
    }
}

using Codewise.Model.WorkspaceModel;

namespace Codewise.Application.Workspace.Usecases;

public sealed record GetSourceFileCoverageRequest(bool IncludeIgnored = false);

public sealed record SourceFileCoverageReport(
    string RootDirectory,
    bool IgnoreFileExists,
    IReadOnlyList<string> IgnoreErrors,
    bool IncludeIgnored,
    SourceFileCoverageSummary Summary,
    IReadOnlyList<SourceFileCoverageEntry> Files);

public sealed record SourceFileCoverageSummary(
    int TotalFiles,
    int Expected,
    int Controlled,
    int Drifted,
    int Unverified,
    int Unregistered,
    int Unmodeled,
    int Ignored,
    int IgnoredRegistered,
    int ArchitectureMismatches);

public sealed record SourceFileCoverageEntry(
    string Path,
    bool Expected,
    bool Ignored,
    string? Status,
    string? ComponentTypeKey,
    string? ComponentTypeName,
    string? ModuleId,
    string? ModuleName,
    string? LayerId,
    string? LayerName,
    string? ComponentId,
    string? ComponentName,
    bool? MatchesTypePath,
    string? StoredSha256,
    string? ActualSha256);

/// <summary>Orchestrates the workspace conformance query.</summary>
public sealed class GetSourceFileCoverage(
    IModuleRepository modules,
    IProjectFileInventory inventory,
    IProjectSourceFileReader sourceFiles,
    IWorkspaceStore workspaces)
{
    public SourceFileCoverageReport Execute(GetSourceFileCoverageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var includeIgnored = request.IncludeIgnored;
        var moduleList = modules.Read();
        var workspace = workspaces.Read();
        var caseSensitive = sourceFiles.PathComparisonIsCaseSensitive;
        var pathComparer = caseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

        var patterns = CollectPatterns(moduleList, caseSensitive);
        var registered = CollectRegisteredComponents(moduleList, pathComparer);
        var registeredPaths = new HashSet<string>(registered.Keys, pathComparer);
        var registeredDirectories = CollectDirectories(registeredPaths, pathComparer);
        var rules = workspace.IgnoreRules;

        // Ignored subtrees are skipped entirely unless the caller asked to see them, a
        // negation rule could re-include something inside them, or a registered file lives
        // inside them. Registered files always stay visible so conflicts can be fixed.
        var files = inventory.EnumerateFiles(directory =>
            includeIgnored
            || rules.HasNegations
            || !rules.IsIgnored(directory, isDirectory: true)
            || registeredDirectories.Contains(directory));

        var snapshot = new List<WorkspaceFile>(files.Count);
        foreach (var file in files)
        {
            var path = file.RelativePath.Replace('\\', '/');
            var actualSha256 = registeredPaths.Contains(path) ? TryComputeSha256(path) : null;
            snapshot.Add(new WorkspaceFile(path, actualSha256));
        }

        var entries = new List<SourceFileCoverageEntry>(snapshot.Count);
        var expected = 0;
        var controlled = 0;
        var drifted = 0;
        var unverified = 0;
        var unregistered = 0;
        var unmodeled = 0;
        var ignored = 0;
        var ignoredRegistered = 0;
        var architectureMismatches = 0;

        foreach (var file in snapshot)
        {
            var path = file.RelativePath;
            var isIgnored = rules.IsIgnored(path, isDirectory: false);
            var match = MatchPattern(patterns, path);
            var component = registered.GetValueOrDefault(path);
            var isRegistered = component is not null;
            var isExpected = !isIgnored && match is not null;
            var sync = SourceFileSynchronization.Compare(
                component?.SourceFile?.Sha256, file.ActualSha256);
            var status = WorkspaceFileClassifier.Classify(
                isIgnored, isRegistered, isExpected, sync);

            if (isIgnored)
            {
                ignored++;
                if (isRegistered)
                {
                    ignoredRegistered++;
                }
            }

            bool? matchesTypePath = null;
            if (component is not null)
            {
                matchesTypePath = GetMatchesTypePath(patterns, component, path);
                if (matchesTypePath == false)
                {
                    architectureMismatches++;
                }

                if (status == WorkspaceFileStatus.Controlled)
                {
                    controlled++;
                }
                else if (status == WorkspaceFileStatus.Drifted)
                {
                    drifted++;
                }
                else
                {
                    unverified++;
                }
            }
            else if (!isIgnored && match is not null)
            {
                unregistered++;
            }
            else if (!isIgnored)
            {
                unmodeled++;
            }

            // Ignore rules remove files from the expected set; the display toggle must not
            // change the derived counts, so ignored files never contribute to them.
            if (isExpected)
            {
                expected++;
            }

            var owner = component is not null
                ? new OwnerInfo(
                    component.TypeUri, component.TypeName,
                    component.ModuleId, component.ModuleName,
                    component.LayerId, component.LayerName)
                : match is not null
                    ? new OwnerInfo(
                        match.TypeUri, match.TypeName,
                        match.ModuleId, match.ModuleName,
                        match.LayerId, match.LayerName)
                    : null;

            // Every non-ignored file is in scope, whether or not a component type expects it.
            // Registered files stay visible even when ignored so conflicts can be fixed.
            var visible = isRegistered || !isIgnored || includeIgnored;
            if (!visible)
            {
                continue;
            }

            entries.Add(new SourceFileCoverageEntry(
                path,
                Expected: isExpected,
                Ignored: isIgnored,
                Status: ToWire(status),
                ComponentTypeKey: owner?.TypeUri,
                ComponentTypeName: owner?.TypeName,
                ModuleId: owner?.ModuleId,
                ModuleName: owner?.ModuleName,
                LayerId: owner?.LayerId,
                LayerName: owner?.LayerName,
                ComponentId: component?.ComponentId,
                ComponentName: component?.ComponentName,
                MatchesTypePath: matchesTypePath,
                StoredSha256: component?.SourceFile?.Sha256,
                ActualSha256: file.ActualSha256));
        }

        entries.Sort((left, right) => pathComparer.Compare(left.Path, right.Path));
        return new SourceFileCoverageReport(
            inventory.RootDirectory,
            workspace.IgnoreFileExists,
            rules.Errors,
            includeIgnored,
            new SourceFileCoverageSummary(
                snapshot.Count,
                expected,
                controlled,
                drifted,
                unverified,
                unregistered,
                unmodeled,
                ignored,
                ignoredRegistered,
                architectureMismatches),
            entries);
    }

    private static string? ToWire(WorkspaceFileStatus? status) => status switch
    {
        WorkspaceFileStatus.Controlled => SourceFileCoverageStatus.Controlled,
        WorkspaceFileStatus.Drifted => SourceFileCoverageStatus.Drifted,
        WorkspaceFileStatus.Unverified => SourceFileCoverageStatus.Unverified,
        WorkspaceFileStatus.Unregistered => SourceFileCoverageStatus.Unregistered,
        _ => null
    };

    private static IReadOnlyList<ComponentTypePattern> CollectPatterns(
        IReadOnlyList<Module> modules,
        bool caseSensitive)
    {
        var patterns = new List<ComponentTypePattern>();
        foreach (var module in modules)
        {
            foreach (var layer in module.Layers)
            {
                foreach (var componentType in layer.ComponentTypes)
                {
                    var template = componentType.EffectiveFilePathTemplate(
                        module.GetComponentTypeHierarchy(layer.Id, componentType.Id));
                    var globText = FilePathTemplateGlob.ToGlob(template, module.RootPath.Value);
                    if (globText is null)
                    {
                        continue;
                    }

                    GlobPattern glob;
                    try
                    {
                        glob = GlobPattern.Parse(globText, caseSensitive);
                    }
                    catch (ArgumentException)
                    {
                        continue;
                    }

                    patterns.Add(new ComponentTypePattern(
                        $"{module.Id}/{layer.Id}/{componentType.Id}",
                        componentType.Name,
                        module.Id,
                        module.Name,
                        layer.Id,
                        layer.Name,
                        glob));
                }
            }
        }

        patterns.Sort(static (left, right) =>
        {
            var specificity = right.Glob.LiteralPrefixLength.CompareTo(left.Glob.LiteralPrefixLength);
            if (specificity != 0)
            {
                return specificity;
            }

            var length = right.Glob.Pattern.Length.CompareTo(left.Glob.Pattern.Length);
            return length != 0 ? length : string.CompareOrdinal(left.TypeUri, right.TypeUri);
        });
        return patterns;
    }

    private static Dictionary<string, RegisteredComponent> CollectRegisteredComponents(
        IReadOnlyList<Module> modules,
        StringComparer pathComparer)
    {
        var registered = new Dictionary<string, RegisteredComponent>(pathComparer);
        foreach (var module in modules)
        {
            foreach (var layer in module.Layers)
            {
                foreach (var componentType in layer.ComponentTypes)
                {
                    foreach (var component in componentType.Components)
                    {
                        if (component.SourceFile is null
                            || string.IsNullOrWhiteSpace(component.SourceFile.RelativePath))
                        {
                            continue;
                        }

                        registered[component.SourceFile.RelativePath.Replace('\\', '/')] =
                            new RegisteredComponent(
                                $"{module.Id}/{layer.Id}/{componentType.Id}",
                                componentType.Name,
                                module.Id,
                                module.Name,
                                layer.Id,
                                layer.Name,
                                component.Id,
                                component.Name,
                                component.SourceFile);
                    }
                }
            }
        }

        return registered;
    }

    private static HashSet<string> CollectDirectories(
        IEnumerable<string> paths,
        StringComparer pathComparer)
    {
        var directories = new HashSet<string>(pathComparer);
        foreach (var path in paths)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (var length = 1; length < segments.Length; length++)
            {
                directories.Add(string.Join('/', segments.Take(length)));
            }
        }

        return directories;
    }

    private static ComponentTypePattern? MatchPattern(
        IReadOnlyList<ComponentTypePattern> patterns,
        string path) =>
        patterns.FirstOrDefault(pattern => pattern.Glob.IsMatch(path));

    private static bool? GetMatchesTypePath(
        IReadOnlyList<ComponentTypePattern> patterns,
        RegisteredComponent component,
        string path)
    {
        var typePattern = patterns.FirstOrDefault(pattern =>
            string.Equals(pattern.TypeUri, component.TypeUri, StringComparison.Ordinal));
        return typePattern?.Glob.IsMatch(path);
    }

    private string? TryComputeSha256(string path)
    {
        try
        {
            return sourceFiles.ComputeSha256(path);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or ArgumentException
            or NotSupportedException)
        {
            return null;
        }
    }

    private sealed record ComponentTypePattern(
        string TypeUri,
        string TypeName,
        string ModuleId,
        string ModuleName,
        string LayerId,
        string LayerName,
        GlobPattern Glob);

    private sealed record OwnerInfo(
        string TypeUri,
        string TypeName,
        string ModuleId,
        string ModuleName,
        string LayerId,
        string LayerName);

    private sealed record RegisteredComponent(
        string TypeUri,
        string TypeName,
        string ModuleId,
        string ModuleName,
        string LayerId,
        string LayerName,
        string ComponentId,
        string ComponentName,
        SourceFile SourceFile);
}

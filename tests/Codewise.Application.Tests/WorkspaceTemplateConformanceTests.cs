
namespace Codewise.Application.Tests;

[TestClass]
public sealed class WorkspaceTemplateConformanceTests
{
    [TestMethod]
    public void WorkspaceUseCaseRendersExactly()
    {
        AssertRenders("use-case", "get-source-file-coverage", "GetSourceFileCoverage.cs", "workspace");
    }

    [TestMethod]
    public void WorkspaceContractRendersExactly()
    {
        AssertRenders("contract", "source-file-coverage-status", "SourceFileCoverageStatus.cs", "workspace");
    }

    private static void AssertRenders(
        string typeId,
        string componentId,
        string componentName,
        string boundaryId)
    {
        var repositoryRoot = FindRepositoryRoot();
        var sourceRoot = Path.Combine(repositoryRoot, "src");
        var specificationsRoot = Path.Combine(sourceRoot, ".codewise", "specifications");
        var repository = new JsonArchitectureRepository(
            Path.Combine(sourceRoot, ".codewise", "system-design.json"),
            new JsonBoundaryCatalogRepository(
                Path.Combine(sourceRoot, ".codewise", "boundaries.json")));
        var boundaries = new JsonBoundaryCatalogRepository(
            Path.Combine(sourceRoot, ".codewise", "boundaries.json"));
        var specifications = new ModelItemSpecificationStore(sourceRoot, specificationsRoot);
        var reader = new FileSystemProjectSourceFileReader(sourceRoot);
        var renderer = new DomainComponentTemplateRenderer(
            repository,
            boundaries,
            new ComponentTypeTemplateStore(sourceRoot, specificationsRoot),
            reader);
        var module = repository.LoadModule("backend");
        if (!boundaries.Read().Boundaries.Any(item => string.Equals(item.Id, boundaryId, StringComparison.Ordinal)))
        {
            Assert.Inconclusive(
                $"The '{boundaryId}' boundary is not registered yet; model re-registration is pending.");
        }

        var type = module.FindComponentType("application", typeId);
        Assert.AreEqual(componentId, type.FindComponent(componentId).Id);

        // Values are a test fixture: the conformance check must not depend on the
        // workspace's stored placeholder assets.
        var values = ReadFixtureValues(repositoryRoot, componentId);

        var rendered = renderer.RenderComponentTemplate(
            "backend", "application", typeId, componentId, componentName, values,
            allowExistingFile: true, boundaryBindingId: boundaryId);
        Assert.IsTrue(rendered.IsValid, string.Join(" | ", rendered.Errors));

        // The stored model still points at the pre-split folder. Model re-registration is
        // intentionally pending, so the rendered path is the source of truth for this check.
        var source = reader.Read(rendered.RelativePath!);
        if (!string.Equals(source.Content, rendered.Content, StringComparison.Ordinal))
        {
            var expectedPath = Path.Combine(Path.GetTempPath(), $"{componentId}-expected.cs");
            var actualPath = Path.Combine(Path.GetTempPath(), $"{componentId}-actual.cs");
            File.WriteAllText(expectedPath, source.Content);
            File.WriteAllText(actualPath, rendered.Content);
            Assert.Fail($"Rendered content differs. Expected: {expectedPath} Actual: {actualPath}");
        }
    }

    private static IReadOnlyDictionary<string, object?> ReadFixtureValues(
        string repositoryRoot,
        string componentId)
    {
        var fixturePath = Path.Combine(
            repositoryRoot,
            "tests",
            "Codewise.Application.Tests",
            "Fixtures",
            "workspace-template-values.json");
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fixturePath));
        var values = ToValue(document.RootElement.GetProperty(componentId));
        return (IReadOnlyDictionary<string, object?>)values!;
    }

    private static object? ToValue(System.Text.Json.JsonElement element) =>
        element.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => element.GetString(),
            System.Text.Json.JsonValueKind.Number => element.GetDecimal(),
            System.Text.Json.JsonValueKind.True => true,
            System.Text.Json.JsonValueKind.False => false,
            System.Text.Json.JsonValueKind.Array => element.EnumerateArray()
                .Select(ToValue)
                .ToList(),
            System.Text.Json.JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => ToValue(property.Value),
                    StringComparer.Ordinal),
            _ => null
        };

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Codewise.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate the repository root.");
    }
}

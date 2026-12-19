
namespace Codewise.Application.Tests;

[TestClass]
public sealed class SourceFileCoverageServiceTests
{
    [TestMethod]
    public void ReportsControlledDriftedAndUnregisteredExpectedFiles()
    {
        using var fixture = new CoverageFixture();
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");
        fixture.Write("src/InvoiceService.cs", "class InvoiceService { }");
        fixture.Write("src/ExtraService.cs", "class ExtraService { }");
        fixture.Write("README.md", "documentation");

        fixture.SetSource("src/UserRepository.cs", sha256: fixture.Hash("src/UserRepository.cs"));
        fixture.SetSource("src/InvoiceService.cs", sha256: new string('0', 64));

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        Assert.AreEqual(4, report.Summary.TotalFiles);
        Assert.AreEqual(3, report.Summary.Expected);
        Assert.AreEqual(1, report.Summary.Controlled);
        Assert.AreEqual(1, report.Summary.Drifted);
        Assert.AreEqual(0, report.Summary.Unverified);
        Assert.AreEqual(1, report.Summary.Unregistered);
        Assert.AreEqual(1, report.Summary.Unmodeled);
        Assert.AreEqual(0, report.Summary.Ignored);

        var controlled = report.Files.Single(file => file.Path == "src/UserRepository.cs");
        Assert.AreEqual(SourceFileCoverageStatus.Controlled, controlled.Status);
        Assert.AreEqual("user-repository", controlled.ComponentId);
        Assert.AreEqual("repository", controlled.ComponentTypeName);
        Assert.AreEqual("module", controlled.ModuleId);
        Assert.AreEqual("layer", controlled.LayerId);
        Assert.AreEqual(true, controlled.MatchesTypePath);
        Assert.AreEqual(controlled.StoredSha256, controlled.ActualSha256);

        var drifted = report.Files.Single(file => file.Path == "src/InvoiceService.cs");
        Assert.AreEqual(SourceFileCoverageStatus.Drifted, drifted.Status);
        Assert.AreEqual("invoice-service", drifted.ComponentId);
        Assert.AreEqual(new string('0', 64), drifted.StoredSha256);
        Assert.AreNotEqual(drifted.StoredSha256, drifted.ActualSha256);

        var unregistered = report.Files.Single(file => file.Path == "src/ExtraService.cs");
        Assert.AreEqual(SourceFileCoverageStatus.Unregistered, unregistered.Status);
        Assert.IsNull(unregistered.ComponentId);
        Assert.IsTrue(unregistered.Expected);
        Assert.IsNull(unregistered.StoredSha256);

        // Non-ignored files outside the model are still listed, so files such as .csproj
        // are visible even though no component type expects them.
        var outsideModel = report.Files.Single(file => file.Path == "README.md");
        Assert.IsFalse(outsideModel.Expected);
        Assert.IsNull(outsideModel.Status);
        Assert.IsNull(outsideModel.ComponentTypeName);
        Assert.IsFalse(outsideModel.Ignored);
    }

    [TestMethod]
    public void RegisteredFilesWithoutAStoredHashAreUnverified()
    {
        using var fixture = new CoverageFixture();
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        Assert.AreEqual(1, report.Summary.TotalFiles);
        Assert.AreEqual(1, report.Summary.Expected);
        Assert.AreEqual(1, report.Summary.Unverified);

        var entry = report.Files.Single();
        Assert.AreEqual(SourceFileCoverageStatus.Unverified, entry.Status);
        Assert.IsNull(entry.StoredSha256);
        Assert.IsNotNull(entry.ActualSha256);
    }

    [TestMethod]
    public void RegisteredModelEntriesWithoutAFileAreNotListed()
    {
        using var fixture = new CoverageFixture();
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        // invoice-service is registered in the sample model, but its file does not exist.
        Assert.IsFalse(report.Files.Any(file => file.ComponentId == "invoice-service"));
    }

    [TestMethod]
    public void IgnoredFilesAreHiddenUntilTheyAreRequested()
    {
        using var fixture = new CoverageFixture();
        fixture.WriteIgnore(SourceFileIgnoreDefaults.Content);
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");
        fixture.Write("bin/Generated.cs", "generated");

        var hidden = fixture.Service.Execute(new GetSourceFileCoverageRequest());
        Assert.AreEqual(1, hidden.Summary.TotalFiles);
        Assert.IsFalse(hidden.Files.Any(file => file.Path == "bin/Generated.cs"));
        Assert.IsFalse(hidden.Files.Any(file => file.Ignored));
        Assert.AreEqual(1, hidden.Summary.Unverified);
        Assert.AreEqual(0, hidden.Summary.Unmodeled);

        var visible = fixture.Service.Execute(new GetSourceFileCoverageRequest(IncludeIgnored: true));
        Assert.AreEqual(2, visible.Summary.TotalFiles);
        Assert.AreEqual(1, visible.Summary.Ignored);
        // Toggling ignored files only changes the displayed entries, not the derived counts.
        Assert.AreEqual(hidden.Summary.Expected, visible.Summary.Expected);
        Assert.AreEqual(hidden.Summary.Unregistered, visible.Summary.Unregistered);
        Assert.AreEqual(hidden.Summary.Unmodeled, visible.Summary.Unmodeled);

        var generated = visible.Files.Single(file => file.Path == "bin/Generated.cs");
        Assert.IsTrue(generated.Ignored);
        Assert.IsFalse(generated.Expected);
        Assert.IsNull(generated.Status);
        // The Codewise data directory is workspace data, not a project file.
        Assert.IsFalse(visible.Files.Any(file => file.Path.StartsWith(".codewise/", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ARegisteredFileStaysVisibleWhenAnIgnoreRuleMatchesIt()
    {
        using var fixture = new CoverageFixture();
        fixture.WriteIgnore(".codewise/\nsrc/UserRepository.cs\n");
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        var entry = report.Files.Single(file => file.Path == "src/UserRepository.cs");
        Assert.IsTrue(entry.Ignored);
        Assert.AreEqual(SourceFileCoverageStatus.Unverified, entry.Status);
        Assert.AreEqual(1, report.Summary.Ignored);
        Assert.AreEqual(1, report.Summary.IgnoredRegistered);
    }

    [TestMethod]
    public void NegationKeepsASpecificFileInTheDerivedSet()
    {
        using var fixture = new CoverageFixture();
        fixture.WriteIgnore(".codewise/\n*.cs\n!src/Keep.cs\n");
        fixture.Write("src/Keep.cs", "keep");
        fixture.Write("src/Drop.cs", "drop");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        // Ignore rules remove files from the expected set, so only Keep.cs remains expected.
        Assert.AreEqual(1, report.Summary.Expected);
        var kept = report.Files.Single(file => file.Path == "src/Keep.cs");
        Assert.IsFalse(kept.Ignored);
        Assert.AreEqual(SourceFileCoverageStatus.Unregistered, kept.Status);
        Assert.IsFalse(report.Files.Any(file => file.Path == "src/Drop.cs"));

        var withIgnored = fixture.Service.Execute(new GetSourceFileCoverageRequest(IncludeIgnored: true));
        var dropped = withIgnored.Files.Single(file => file.Path == "src/Drop.cs");
        Assert.IsTrue(dropped.Ignored);
    }

    [TestMethod]
    public void ARegisteredFileInsideAnIgnoredDirectoryStaysVisible()
    {
        using var fixture = new CoverageFixture();
        fixture.Write("bin/UserRepository.cs", "class UserRepository { }");
        fixture.SetSource("src/UserRepository.cs", newPath: "bin/UserRepository.cs");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        var entry = report.Files.Single(file => file.Path == "bin/UserRepository.cs");
        Assert.IsTrue(entry.Ignored);
        Assert.AreEqual(SourceFileCoverageStatus.Unverified, entry.Status);
        Assert.AreEqual(1, report.Summary.IgnoredRegistered);
    }

    [TestMethod]
    public void ARegisteredPathOutsideItsTypeTemplateIsReportedAsMismatch()
    {
        using var fixture = new CoverageFixture();
        fixture.Write("docs/UserRepository.cs", "class UserRepository { }");
        fixture.SetSource(
            "src/UserRepository.cs",
            newPath: "docs/UserRepository.cs",
            sha256: fixture.Hash("docs/UserRepository.cs"));

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        var entry = report.Files.Single();
        Assert.AreEqual("docs/UserRepository.cs", entry.Path);
        Assert.IsFalse(entry.Expected);
        Assert.AreEqual(SourceFileCoverageStatus.Controlled, entry.Status);
        Assert.AreEqual(false, entry.MatchesTypePath);
        Assert.AreEqual(1, report.Summary.ArchitectureMismatches);
    }

    [TestMethod]
    public void BuiltInDefaultsIgnoreTheConfiguredDataDirectory()
    {
        using var fixture = new CoverageFixture(".cw");
        fixture.Write(".cw/architecture.json", "model");
        fixture.Write("src/UserRepository.cs", "class UserRepository { }");

        var report = fixture.Service.Execute(new GetSourceFileCoverageRequest());

        Assert.AreEqual(1, report.Summary.TotalFiles);
        Assert.IsFalse(report.Files.Any(file => file.Path.StartsWith(".cw/", StringComparison.Ordinal)));
        Assert.AreEqual(
            SourceFileCoverageStatus.Unverified,
            report.Files.Single(file => file.Path == "src/UserRepository.cs").Status);

        var visible = fixture.Service.Execute(new GetSourceFileCoverageRequest(IncludeIgnored: true));
        Assert.AreEqual(1, visible.Summary.TotalFiles);
        Assert.IsFalse(visible.Files.Any(file => file.Path.StartsWith(".cw/", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void DefaultRulesUseTheConfiguredDataDirectory()
    {
        var content = SourceFileIgnoreDefaults.Create(".cw");

        StringAssert.Contains(content, ".cw/");
        Assert.IsFalse(content.Contains(".codewise/", StringComparison.Ordinal));
    }

    private sealed class CoverageFixture : IDisposable
    {
        private readonly InMemoryArchitectureRepository _repository;
        private readonly FileSystemProjectSourceFileReader _reader;

        public CoverageFixture(string codewiseDirectory = ".codewise")
        {
            CodewiseDirectory = codewiseDirectory;
            Root = Path.Combine(Path.GetTempPath(), $"codewise-coverage-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Root);
            _repository = TestArchitecture.CreateMemoryRepository();
            _reader = new FileSystemProjectSourceFileReader(Root);

            Service = new GetSourceFileCoverage(
                _repository,
                new FileSystemProjectFileInventory(Root, Path.Combine(Root, codewiseDirectory)),
                _reader,
                new FileWorkspaceStore(Root, Path.Combine(Root, codewiseDirectory)));
        }

        public string Root { get; }

        public string CodewiseDirectory { get; }

        public GetSourceFileCoverage Service { get; }

        public void Write(string relativePath, string content)
        {
            var path = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        public void WriteIgnore(string content) => Write($"{CodewiseDirectory}/ignore", content);

        public string Hash(string relativePath) => _reader.ComputeSha256(relativePath);

        public void SetSource(string currentPath, string? newPath = null, string? sha256 = null)
        {
            var modules = _repository.Load();
            var module = modules.Single(item => Components(item)
                .Any(component => component.SourceFile?.RelativePath == currentPath));
            var component = Components(module)
                .Single(item => item.SourceFile?.RelativePath == currentPath);
            var source = component.SourceFile!;
            component.Update(
                component.Name,
                component.BoundaryBindingId,
                new SourceFile(newPath ?? source.RelativePath, sha256 ?? source.Sha256));
            _repository.Save(module);
        }

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }

        private static IEnumerable<Component> Components(Module module) =>
            module.Layers
                .SelectMany(layer => layer.ComponentTypes)
                .SelectMany(type => type.Components)
                .Where(component => component.SourceFile is not null);
    }
}



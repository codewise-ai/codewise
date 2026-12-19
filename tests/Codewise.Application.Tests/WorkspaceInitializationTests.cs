namespace Codewise.Application.Tests;

/// <summary>
/// Exercises the workspace initialization, verification and open use cases through the real
/// infrastructure adapters, so the persisted file formats and workflows are covered exactly
/// as the CLI drives them.
/// </summary>
[TestClass]
public sealed class WorkspaceInitializationTests
{
    private static readonly YamlCodewiseConfigurationStore Configurations = new();
    private static readonly RepositoryLayoutLocator Layout = new();
    private static readonly JsonArchitectureStore Models = new();
    private static readonly JsonBoundaryCatalogStore Boundaries = new();
    private static readonly FileSystemIgnorePolicyFileStore IgnorePolicies = new();

    private static InitializeWorkspace CreateInitialize() =>
        new(Layout, Configurations, Models, Boundaries, IgnorePolicies);

    private static OpenArchitectureWorkspace CreateOpen() =>
        new(Layout, Configurations, Models, Boundaries, CreateInitialize());

    private static VerifyArchitecture CreateVerify() => new(Layout, Configurations, Models);

    [TestMethod]
    public void Initialize_WritesPortAndDataDirectoryAndCreatesDataDirectory()
    {
        using var source = new TemporaryProject();

        var result = CreateInitialize().Execute(new(source.Root, 43127, "project data"));

        Assert.AreEqual(43127, result.Configuration.Port);
        Assert.AreEqual("project data", result.Configuration.CodewiseDirectory);
        Assert.IsTrue(Directory.Exists(Path.Combine(source.Root, "project data")));
        Assert.IsTrue(File.Exists(result.ConfigurationPath));
        var yaml = File.ReadAllText(result.ConfigurationPath);
        Assert.AreEqual(
            $"codewiseDirectory: \"project data\"{Environment.NewLine}port: 43127{Environment.NewLine}",
            yaml);

        var loaded = Configurations.Read(source.Root);
        Assert.AreEqual(result.Configuration, loaded);

        var modelPath = Path.Combine(source.Root, "project data", "system-design.json");
        Assert.IsTrue(File.Exists(modelPath));
        var boundaryPath = Path.Combine(source.Root, "project data", "boundaries.json");
        Assert.IsTrue(File.Exists(boundaryPath));
        Assert.AreEqual(0, new JsonArchitectureRepository(
            modelPath, new JsonBoundaryCatalogRepository(boundaryPath)).Load().Count);
        Assert.IsFalse(File.Exists(Path.Combine(source.Root, "project data", "product.json")));
    }

    [TestMethod]
    public void Initialize_CreatesDefaultDataDirectoryInsideConfigurationDirectory()
    {
        using var source = new TemporaryProject();

        var result = CreateInitialize().Execute(new(
            source.Root,
            CodewiseConfiguration.DefaultPort,
            CodewiseConfiguration.DefaultCodewiseDirectory));

        Assert.AreEqual(".codewise", result.Configuration.CodewiseDirectory);
        Assert.IsTrue(Directory.Exists(Path.Combine(source.Root, ".codewise")));
        StringAssert.Contains(File.ReadAllText(result.ConfigurationPath), "codewiseDirectory: \".codewise\"");
    }

    [TestMethod]
    public void Initialize_RejectsSecondInitializationWithoutOverwritingSettings()
    {
        using var source = new TemporaryProject();
        var initialize = CreateInitialize();
        initialize.Execute(new(source.Root, 43127, "codewise"));
        var configurationPath = Path.Combine(source.Root, "codewise.yaml");
        var original = File.ReadAllText(configurationPath);

        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => initialize.Execute(new(source.Root, 43129, "other")));

        StringAssert.Contains(exception.Message, "only be run once");
        Assert.AreEqual(original, File.ReadAllText(configurationPath));
        Assert.IsFalse(Directory.Exists(Path.Combine(source.Root, "other")));
    }

    [TestMethod]
    public void Initialize_RejectsInvalidPort()
    {
        using var source = new TemporaryProject();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateInitialize().Execute(new(source.Root, 0, "codewise")));
        Assert.IsFalse(File.Exists(Path.Combine(source.Root, "codewise.yaml")));
    }

    [TestMethod]
    public void Read_RejectsInvalidConfiguration()
    {
        using var source = new TemporaryProject();
        File.WriteAllText(Path.Combine(source.Root, "codewise.yaml"), "codewiseDirectory: .\nport: 70000\n");

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Configurations.Read(source.Root));
    }

    [TestMethod]
    public void Read_RequiresTheSinglePortSetting()
    {
        using var source = new TemporaryProject();
        File.WriteAllText(Path.Combine(source.Root, "codewise.yaml"), "codewiseDirectory: .\nuiPort: 43129\nmcpPort: 43130\n");

        Assert.ThrowsExactly<InvalidDataException>(() => Configurations.Read(source.Root));
    }

    [TestMethod]
    public void FindConfigurationDirectory_FindsConfigurationInParent()
    {
        using var source = new TemporaryProject();
        var nestedDirectory = Path.Combine(source.Root, "src", "Codewise.Ui");
        Directory.CreateDirectory(nestedDirectory);
        File.WriteAllText(Path.Combine(source.Root, "codewise.yaml"), "codewiseDirectory: .\nport: 43127\n");

        Assert.AreEqual(source.Root, Layout.FindConfigurationDirectory(nestedDirectory));
    }

    [TestMethod]
    public void VerifyArchitecture_LoadsAnInitializedWorkspace()
    {
        using var source = new TemporaryProject();
        CreateInitialize().Execute(new(source.Root, 43127, "codewise"));

        CreateVerify().Execute(new(source.Root, source.Root));
    }

    [TestMethod]
    public void VerifyArchitecture_FailsBeforeInitialization()
    {
        using var source = new TemporaryProject();

        var exception = Assert.ThrowsExactly<FileNotFoundException>(
            () => CreateVerify().Execute(new(source.Root, source.Root)));

        StringAssert.Contains(exception.Message, "Run 'codewise init' first.");
    }

    [TestMethod]
    public void OpenArchitectureWorkspace_InitializesAnUninitializedWorkspaceWithDefaults()
    {
        using var source = new TemporaryProject();

        var workspace = CreateOpen().Execute(new(null, source.Root));

        Assert.AreEqual(Path.GetFullPath(source.Root), workspace.SourceDirectory);
        Assert.AreEqual(CodewiseConfiguration.DefaultPort, workspace.Configuration.Port);
        Assert.AreEqual(
            CodewiseConfiguration.DefaultCodewiseDirectory,
            workspace.Configuration.CodewiseDirectory);
        Assert.IsTrue(File.Exists(Path.Combine(source.Root, "codewise.yaml")));
        Assert.IsTrue(File.Exists(Path.Combine(workspace.DataDirectory, "system-design.json")));
        Assert.IsTrue(File.Exists(Path.Combine(workspace.DataDirectory, "boundaries.json")));
        Assert.IsTrue(File.Exists(Path.Combine(workspace.DataDirectory, "ignore")));
        Assert.AreEqual(0, workspace.Repository.Load().Count);
    }

    [TestMethod]
    public void OpenArchitectureWorkspace_LoadsConfigurationAndRecreatesAMissingModel()
    {
        using var source = new TemporaryProject();
        CreateInitialize().Execute(new(source.Root, 43127, ".codewise"));

        var workspace = CreateOpen().Execute(new(null, source.Root));

        Assert.AreEqual(Path.GetFullPath(source.Root), workspace.SourceDirectory);
        Assert.AreEqual(43127, workspace.Configuration.Port);
        Assert.IsTrue(Directory.Exists(workspace.DataDirectory));
        Assert.AreEqual(0, workspace.Repository.Load().Count);

        var modelPath = Path.Combine(workspace.DataDirectory, "system-design.json");
        Assert.IsTrue(File.Exists(modelPath));
        Assert.IsFalse(File.Exists(Path.Combine(workspace.DataDirectory, "product.json")));
        File.Delete(modelPath);

        var reopened = CreateOpen().Execute(new(null, source.Root));
        Assert.IsTrue(File.Exists(modelPath));
        Assert.AreEqual(0, reopened.Repository.Load().Count);
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-init-tests-{Guid.NewGuid():N}");

        public TemporaryProject() => Directory.CreateDirectory(Root);

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}

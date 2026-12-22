namespace Codewise.Application.Tests;

[TestClass]
public sealed class FilePathTemplateGlobTests
{
    [TestMethod]
    public void PlaceholdersBecomeSingleSegmentWildcards()
    {
        Assert.AreEqual("src/*.cs", FilePathTemplateGlob.ToGlob("src/{{ componentId }}.cs"));
        Assert.AreEqual(
            "src/*/*/*.cs",
            FilePathTemplateGlob.ToGlob("src/{{ module }}/{{ layer }}/{{ componentId }}.cs"));
    }

    [TestMethod]
    public void SeparatorsAndRelativePrefixesAreNormalized()
    {
        Assert.AreEqual("src/*.cs", FilePathTemplateGlob.ToGlob(".\\src\\{{ componentId }}.cs"));
        Assert.AreEqual("src/*.cs", FilePathTemplateGlob.ToGlob("./src/{{ componentId }}.cs"));
        Assert.AreEqual("src/*.cs", FilePathTemplateGlob.ToGlob("/src/{{ componentId }}.cs"));
    }

    [TestMethod]
    public void EmptyTemplatesReturnNull()
    {
        Assert.IsNull(FilePathTemplateGlob.ToGlob(null));
        Assert.IsNull(FilePathTemplateGlob.ToGlob("   "));
        Assert.IsNull(FilePathTemplateGlob.ToGlob("/"));
        Assert.IsNull(FilePathTemplateGlob.ToGlob("./"));
    }

    [TestMethod]
    public void APlaceholderWildcardDoesNotCrossDirectoryBoundaries()
    {
        var glob = GlobPattern.Parse(FilePathTemplateGlob.ToGlob("src/{{ componentId }}.cs")!, caseSensitive: false);

        Assert.IsTrue(glob.IsMatch("src/Program.cs"));
        Assert.IsFalse(glob.IsMatch("src/nested/Program.cs"));
    }

    [TestMethod]
    public void ModuleRootIsPrefixedToTheTemplateGlob()
    {
        Assert.AreEqual(
            "src/*.cs",
            FilePathTemplateGlob.ToGlob("src/{{ componentId }}.cs", "."));
        Assert.AreEqual(
            "apps/web/src/*.cs",
            FilePathTemplateGlob.ToGlob("./src/{{ componentId }}.cs", "./apps/web/"));
        Assert.AreEqual(
            "apps/Web App/src/*.cs",
            FilePathTemplateGlob.ToGlob("src/{{ componentId }}.cs", "apps/Web App"));

        var glob = GlobPattern.Parse(
            FilePathTemplateGlob.ToGlob("src/{{ componentId }}.cs", "apps/Web App")!,
            caseSensitive: false);
        Assert.IsTrue(glob.IsMatch("apps/Web App/src/Program.cs"));
        Assert.IsFalse(glob.IsMatch("apps/web/src/Program.cs"));
    }
}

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
}

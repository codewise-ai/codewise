namespace Codewise.Application.Tests;

[TestClass]
public sealed class GlobPatternTests
{
    [TestMethod]
    public void SingleStarMatchesWithinOneSegment()
    {
        var glob = GlobPattern.Parse("src/*.cs", caseSensitive: false);

        Assert.IsTrue(glob.IsMatch("src/Program.cs"));
        Assert.IsFalse(glob.IsMatch("src/nested/Program.cs"));
        Assert.IsFalse(glob.IsMatch("Program.cs"));
    }

    [TestMethod]
    public void DoubleStarMatchesZeroOrMoreSegments()
    {
        var glob = GlobPattern.Parse("src/**/*.cs", caseSensitive: false);

        Assert.IsTrue(glob.IsMatch("src/Program.cs"));
        Assert.IsTrue(glob.IsMatch("src/a/Program.cs"));
        Assert.IsTrue(glob.IsMatch("src/a/b/Program.cs"));
        Assert.IsFalse(glob.IsMatch("other/a/Program.cs"));
    }

    [TestMethod]
    public void QuestionMarkAndCharacterClassesAreSupported()
    {
        var glob = GlobPattern.Parse("src/File?.[ch]", caseSensitive: false);

        Assert.IsTrue(glob.IsMatch("src/File1.c"));
        Assert.IsTrue(glob.IsMatch("src/FileA.h"));
        Assert.IsFalse(glob.IsMatch("src/File12.c"));
    }
}

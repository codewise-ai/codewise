namespace Codewise.Application.Tests;

[TestClass]
public sealed class IgnoreRuleSetTests
{
    [TestMethod]
    public void DirectoryOnlyRuleIgnoresTheDirectoryAndItsContents()
    {
        var rules = IgnoreRuleSet.Parse("bin/", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("bin", isDirectory: true));
        Assert.IsTrue(rules.IsIgnored("bin/Debug/app.dll", isDirectory: false));
        Assert.IsTrue(rules.IsIgnored("src/bin/app.dll", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("bin", isDirectory: false));
    }

    [TestMethod]
    public void NegationReincludesAFile()
    {
        var rules = IgnoreRuleSet.Parse("*.log\n!important.log", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("debug.log", isDirectory: false));
        Assert.IsTrue(rules.IsIgnored("logs/debug.log", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("important.log", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("logs/important.log", isDirectory: false));
        Assert.IsTrue(rules.HasNegations);
    }

    [TestMethod]
    public void IgnoredParentCannotBeReincluded()
    {
        var rules = IgnoreRuleSet.Parse("build/\n!build/keep.txt", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("build", isDirectory: true));
        Assert.IsTrue(rules.IsIgnored("build/keep.txt", isDirectory: false));
    }

    [TestMethod]
    public void AnchoredPatternOnlyMatchesTheProjectRoot()
    {
        var rules = IgnoreRuleSet.Parse("/root.txt", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("root.txt", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("src/root.txt", isDirectory: false));
    }

    [TestMethod]
    public void DoubleStarMatchesNestedDirectories()
    {
        var rules = IgnoreRuleSet.Parse("src/**/temp.cs", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("src/temp.cs", isDirectory: false));
        Assert.IsTrue(rules.IsIgnored("src/a/temp.cs", isDirectory: false));
        Assert.IsTrue(rules.IsIgnored("src/a/b/temp.cs", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("other/temp.cs", isDirectory: false));
    }

    [TestMethod]
    public void TheLastMatchingRuleWins()
    {
        var rules = IgnoreRuleSet.Parse("*.cs\n!src/*.cs", caseSensitive: false);

        Assert.IsTrue(rules.IsIgnored("Other.cs", isDirectory: false));
        Assert.IsFalse(rules.IsIgnored("src/Program.cs", isDirectory: false));
    }

    [TestMethod]
    public void CommentsAndBlankLinesAreIgnored()
    {
        var rules = IgnoreRuleSet.Parse("# generated files\n\n   \n*.tmp", caseSensitive: true);

        Assert.IsTrue(rules.IsIgnored("scratch.tmp", isDirectory: false));
        Assert.AreEqual(0, rules.Errors.Count);
    }

    [TestMethod]
    public void InvalidPatternsAreReportedAndSkipped()
    {
        var rules = IgnoreRuleSet.Parse("# comment\n!\n*.tmp", caseSensitive: false);

        Assert.AreEqual(1, rules.Errors.Count);
        StringAssert.Contains(rules.Errors[0], "Line 2");
        Assert.IsTrue(rules.IsIgnored("scratch.tmp", isDirectory: false));
    }

    [TestMethod]
    public void CaseSensitivityIsConfigurable()
    {
        var sensitive = IgnoreRuleSet.Parse("*.LOG", caseSensitive: true);
        var insensitive = IgnoreRuleSet.Parse("*.LOG", caseSensitive: false);

        Assert.IsFalse(sensitive.IsIgnored("debug.log", isDirectory: false));
        Assert.IsTrue(insensitive.IsIgnored("debug.log", isDirectory: false));
    }
}

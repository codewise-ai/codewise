
namespace Codewise.Application.Tests;

[TestClass]
public sealed class PlaceholderShapeTests
{
    [TestMethod]
    public void ReplacePlaceholders_RejectsRecordFields()
    {
        var type = CreateType();

        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders(
        [
            new ComponentPlaceholder(
                "entities", "Entities",
                PlaceholderValueKind.Record, true,
                [
                    new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, []),
                    new PlaceholderField("key", null, PlaceholderValueKind.Record, true, false, [])
                ])
        ]));
    }

    [TestMethod]
    public void ReplacePlaceholders_RejectsRecordWithoutFields()
    {
        var type = CreateType();

        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders(
        [
            new ComponentPlaceholder("entities", "Entities",
                PlaceholderValueKind.Record, false, [])
        ]));
    }

    [TestMethod]
    public void ReplacePlaceholders_RejectsFieldsOnScalarPlaceholders()
    {
        var type = CreateType();

        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders(
        [
            new ComponentPlaceholder("connection", "Connection",
                PlaceholderValueKind.Text, false,
                [
                    new PlaceholderField("host", null, PlaceholderValueKind.Text, true, false, [])
                ])
        ]));
    }

    [TestMethod]
    public void ReplacePlaceholders_RejectsDuplicateAndInvalidFieldIdentifiers()
    {
        var type = CreateType();
        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders(
        [
            Structured(
                new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, []),
                new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, []))
        ]));

        Assert.Throws<ArgumentException>(() => type.ReplacePlaceholders(
        [
            Structured(new PlaceholderField("Name", null, PlaceholderValueKind.Text, true, false, []))
        ]));
    }

    [TestMethod]
    public void ReplacePlaceholders_RejectsRecordsNestedInsideRecords()
    {
        var type = CreateType();

        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders([Structured(Chain(1))]));
        Assert.Throws<InvalidOperationException>(() => type.ReplacePlaceholders([Structured(Chain(2))]));
    }

    [TestMethod]
    public void PlaceholderValueKinds_ParsesCanonicalValuesAndRejectsAliases()
    {
        Assert.AreEqual(PlaceholderValueKind.Text, PlaceholderValueKinds.Parse("text", "value"));
        Assert.AreEqual(PlaceholderValueKind.File, PlaceholderValueKinds.Parse("file", "value"));
        Assert.AreEqual(PlaceholderValueKind.Record, PlaceholderValueKinds.Parse("record", "value"));
        Assert.Throws<ArgumentException>(() => PlaceholderValueKinds.Parse("string", "value"));
        Assert.Throws<ArgumentException>(() => PlaceholderValueKinds.Parse("json", "value"));
        Assert.Throws<ArgumentException>(() => PlaceholderValueKinds.Parse(null, "value"));
    }

    private static ComponentType CreateType() => new("repository", "Repository", "concrete");

    private static ComponentPlaceholder Structured(params PlaceholderField[] fields) =>
        new("entities", "Entities",
            PlaceholderValueKind.Record, false, fields);

    private static PlaceholderField Chain(int depth) =>
        depth == 0
            ? new PlaceholderField("leaf", null, PlaceholderValueKind.Text, true, false, [])
            : new PlaceholderField($"level{depth}", null, PlaceholderValueKind.Record, true, false,
            [
                Chain(depth - 1)
            ]);
}

namespace Codewise.Application.Tests;

[TestClass]
public sealed class JsonPlaceholderValueFormatTests
{
    private static readonly JsonPlaceholderValueFormat Format = new();

    [TestMethod]
    public void Parse_ReadsTextAsAQuotedScalar()
    {
        Assert.IsTrue(Format.TryParse("\"Acme.Ordering\"", "value", out var value, out var errors));

        Assert.AreEqual(0, errors.Count);
        var scalar = (ParsedScalar)value!;
        Assert.AreEqual("Acme.Ordering", scalar.Value);
        Assert.IsFalse(scalar.IsPlain);
        Assert.IsFalse(scalar.IsNull);
    }

    [TestMethod]
    public void Parse_KeepsNumbersAndBooleansPlain()
    {
        Assert.IsTrue(Format.TryParse("1.5", "value", out var number, out _));
        Assert.AreEqual(new ParsedScalar("1.5", IsPlain: true, IsNull: false), number);

        Assert.IsTrue(Format.TryParse("true", "value", out var boolean, out _));
        Assert.AreEqual(new ParsedScalar("true", IsPlain: true, IsNull: false), boolean);
    }

    [TestMethod]
    public void Parse_ReadsRecordsAndArrays()
    {
        Assert.IsTrue(
            Format.TryParse(
                """{"database":"orders","ports":[5432,5433]}""",
                "value",
                out var value,
                out var errors));

        Assert.AreEqual(0, errors.Count);
        var record = (IReadOnlyDictionary<string, object?>)value!;
        Assert.AreEqual(new ParsedScalar("orders", IsPlain: false, IsNull: false), record["database"]);
        var ports = (IReadOnlyList<object?>)record["ports"]!;
        CollectionAssert.AreEqual(
            new object?[]
            {
                new ParsedScalar("5432", IsPlain: true, IsNull: false),
                new ParsedScalar("5433", IsPlain: true, IsNull: false),
            },
            ports.ToArray());
    }

    [TestMethod]
    public void Parse_RejectsInvalidJson()
    {
        Assert.IsFalse(Format.TryParse("{not json}", "value", out _, out var errors));
        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0], "invalid JSON");
    }

    [TestMethod]
    public void Parse_RejectsDuplicateMembers()
    {
        Assert.IsFalse(
            Format.TryParse("""{"name":"a","name":"b"}""", "value", out _, out var errors));
        Assert.IsTrue(errors.Any(error => error.Contains("declared more than once")));
    }

    [TestMethod]
    public void Parse_TreatsAnEmptySubmissionAsAnEmptyString()
    {
        Assert.IsTrue(Format.TryParse("  ", "value", out var value, out _));
        Assert.AreEqual(new ParsedScalar(string.Empty, IsPlain: false, IsNull: false), value);
    }

    [TestMethod]
    public void Format_WritesScalarsAsJson()
    {
        Assert.AreEqual("\"Acme\"\n", Format.Format("Acme", TextPlaceholder()));
        Assert.AreEqual("1.5\n", Format.Format(1.5m, NumberPlaceholder()));
        Assert.AreEqual("true\n", Format.Format(true, BooleanPlaceholder()));
    }

    [TestMethod]
    public void Format_WritesMultilineTextAsAnEscapedJsonString()
    {
        Assert.AreEqual(
            "\"Server=localhost;\\nDatabase=orders\"\n",
            Format.Format("Server=localhost;\nDatabase=orders", TextPlaceholder()));
    }

    [TestMethod]
    public void Format_WritesARecordInDeclaredFieldOrder()
    {
        var shape = RecordPlaceholder();
        var value = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["second"] = 2m,
            ["first"] = "one",
        };

        Assert.AreEqual(
            "{\n  \"first\": \"one\",\n  \"second\": 2\n}\n",
            Format.Format(value, shape));
    }

    [TestMethod]
    public void Format_WritesManyValuesAsAnArray()
    {
        var shape = new ComponentPlaceholder(
            "tags",
            "Tags",
            PlaceholderValueKind.Text,
            Many: true,
            Fields: []);

        Assert.AreEqual("[\n  \"a\",\n  \"b\"\n]\n", Format.Format(new List<string> { "a", "b" }, shape));
    }

    [TestMethod]
    public void RoundTrip_PreservesTheFormattedValue()
    {
        var shape = RecordPlaceholder();
        var original = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["first"] = "one",
            ["second"] = 2m,
        };

        var json = Format.Format(original, shape);
        Assert.IsTrue(Format.TryParse(json, "value", out var parsed, out var errors));
        Assert.AreEqual(0, errors.Count);
        Assert.AreEqual(json, Format.Format(parsed, shape));
    }

    private static ComponentPlaceholder TextPlaceholder() =>
        new("value", "Value", PlaceholderValueKind.Text, false, []);

    private static ComponentPlaceholder NumberPlaceholder() =>
        new("value", "Value", PlaceholderValueKind.Number, false, []);

    private static ComponentPlaceholder BooleanPlaceholder() =>
        new("value", "Value", PlaceholderValueKind.Boolean, false, []);

    private static ComponentPlaceholder RecordPlaceholder() =>
        new(
            "settings",
            "Settings",
            PlaceholderValueKind.Record,
            Many: false,
            Fields:
            [
                new PlaceholderField("first", "First", PlaceholderValueKind.Text, true, false, []),
                new PlaceholderField("second", "Second", PlaceholderValueKind.Number, true, false, []),
            ]);
}

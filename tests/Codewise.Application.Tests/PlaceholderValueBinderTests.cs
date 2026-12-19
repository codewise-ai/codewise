
namespace Codewise.Application.Tests;

[TestClass]
public sealed class PlaceholderValueBinderTests
{
    [TestMethod]
    public void Bind_KeepsTextValuesUnchanged()
    {
        var binding = Bind(
            new Dictionary<string, string> { ["db-connection"] = "|-\n  Server=localhost;\n  Database=orders" },
            [new ComponentPlaceholder("db-connection", "Connection", PlaceholderValueKind.Text, false, [])]);

        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        Assert.AreEqual("Server=localhost;\nDatabase=orders", binding.Values["db-connection"]);
    }

    [TestMethod]
    public void Bind_KeepsFilePathsUnchanged()
    {
        var binding = Bind(
            new Dictionary<string, string> { ["schema-file"] = "src/schema.sql" },
            [new ComponentPlaceholder("schema-file", "Schema file", PlaceholderValueKind.File, false, [])]);

        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        Assert.AreEqual("src/schema.sql", binding.Values["schema-file"]);
    }

    [TestMethod]
    public void Bind_ReadsTextListsFromYamlSequences()
    {
        var placeholder = new ComponentPlaceholder("tags", "Tags", PlaceholderValueKind.Text, true, []);
        var binding = Bind(
            new Dictionary<string, string> { ["tags"] = "- read-model\n- write-model\n" },
            [placeholder]);

        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        CollectionAssert.AreEqual(
            new[] { "read-model", "write-model" },
            ((IReadOnlyList<string>)binding.Values["tags"]!).ToArray());
    }

    [TestMethod]
    public void Bind_BuildsTypedGraphForStructuredValues()
    {
        var binding = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """
                [
                  {
                    "name": "Order",
                    "table": "orders",
                    "count": 7,
                    "cached": true,
                    "tags": ["a", "b"]
                  }
                ]
                """
            },
            [Entities()]);

        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        var items = (IReadOnlyList<object?>)binding.Values["entities"]!;
        Assert.AreEqual(1, items.Count);
        var entity = (IReadOnlyDictionary<string, object?>)items[0]!;
        Assert.AreEqual("Order", entity["name"]);
        Assert.AreEqual(7m, entity["count"]);
        Assert.AreEqual(true, entity["cached"]);
        CollectionAssert.AreEqual(new object?[] { "a", "b" }, ((IReadOnlyList<object?>)entity["tags"]!).ToArray());
        Assert.IsFalse(entity.ContainsKey("note"), "Optional fields that are absent must not be synthesized.");
    }

    [TestMethod]
    public void Bind_ReportsMissingRequiredFieldsWithTheModelPath()
    {
        var binding = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """[{ "name": "Order" }]"""
            },
            [Entities()]);

        StringAssert.Contains(string.Join(" ", binding.Errors), "placeholders[\"entities\"][0].table: a value is required.");
    }

    [TestMethod]
    public void Bind_RejectsUnknownAndNullMembers()
    {
        var binding = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """
                [{
                  "name": "Order",
                  "table": null,
                  "primaryKey": "id"
                }]
                """
            },
            [Entities()]);

        var joined = string.Join(" ", binding.Errors);
        StringAssert.Contains(joined, "placeholders[\"entities\"][0].table: expected a string.");
        StringAssert.Contains(joined, "placeholders[\"entities\"][0].primaryKey: unknown member.");
    }

    [TestMethod]
    public void Bind_RejectsDuplicateMappingKeys()
    {
        var binding = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """
                [{
                  "name": "Order",
                  "name": "Order again",
                  "table": "orders"
                }]
                """
            },
            [Entities()]);

        var joined = string.Join(" ", binding.Errors);
        StringAssert.Contains(joined, "placeholders[\"entities\"]: invalid YAML.");
        StringAssert.Contains(joined, "Duplicate key", StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public void Bind_RejectsWrongTypesAndNonArrays()
    {
        var wrongType = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """[{ "name": "Order", "table": "orders", "count": "7" }]"""
            },
            [Entities()]);
        StringAssert.Contains(string.Join(" ", wrongType.Errors), "placeholders[\"entities\"][0].count: expected a number.");

        var notArray = Bind(
            new Dictionary<string, string>
            {
                ["entities"] = """{ "name": "Order" }"""
            },
            [Entities()]);
        StringAssert.Contains(string.Join(" ", notArray.Errors), "because the placeholder is declared many.");
    }

    [TestMethod]
    public void Bind_ReportsInvalidYamlWithThePlaceholderPath()
    {
        var binding = Bind(
            new Dictionary<string, string> { ["entities"] = "[{ \"name\": ]" },
            [Entities()]);

        StringAssert.Contains(string.Join(" ", binding.Errors), "placeholders[\"entities\"]: invalid YAML.");
    }

    [TestMethod]
    public void Describe_ListsTheDeclaredFieldsAndRequirements()
    {
        var description = PlaceholderValueBinder.Describe(Entities());

        StringAssert.Contains(description, "placeholders[\"entities\"]: expected a YAML sequence of objects with fields");
        StringAssert.Contains(description, "name (string, required)");
        StringAssert.Contains(description, "cached (boolean)");
        StringAssert.Contains(description, "tags (string, many)");
    }

    [TestMethod]
    public void Format_EmitsLiteralBlocksForMultilineText()
    {
        Assert.AreEqual(
            "|-\n  Server=localhost;\n  Database=orders\n",
            Format("Server=localhost;\nDatabase=orders", TextPlaceholder()));

        Assert.AreEqual(
            "|\n  a\n",
            Format("a\n", TextPlaceholder()));

        Assert.AreEqual(
            "|+\n  a\n\n",
            Format("a\n\n", TextPlaceholder()));
    }

    [TestMethod]
    public void Format_QuotesValuesThatYamlWouldMisread()
    {
        Assert.AreEqual("\"no\"\n", Format("no", TextPlaceholder()));
        Assert.AreEqual("\"1.5\"\n", Format("1.5", TextPlaceholder()));
        Assert.AreEqual("\"...\"\n", Format("...", TextPlaceholder()));
        Assert.AreEqual("Acme.Ordering\n", Format("Acme.Ordering", TextPlaceholder()));
    }

    [TestMethod]
    public void Format_WritesTextListsAsSequences()
    {
        var placeholder = new ComponentPlaceholder("tags", "Tags", PlaceholderValueKind.Text, true, []);
        Assert.AreEqual(
            "- read-model\n- write-model\n",
            Format(new object?[] { "read-model", "write-model" }, placeholder));
    }

    [TestMethod]
    public void Format_AllowsMultilineItemsInTextLists()
    {
        var placeholder = new ComponentPlaceholder("tags", "Tags", PlaceholderValueKind.Text, true, []);
        var value = new object?[] { "a\nb", "c" };
        var yaml = Format(value, placeholder);

        Assert.AreEqual("- |-\n  a\n  b\n- c\n", yaml);
        var binding = Bind(
            new Dictionary<string, string> { ["tags"] = yaml },
            [placeholder]);
        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        CollectionAssert.AreEqual(
            new[] { "a\nb", "c" },
            ((IReadOnlyList<string>)binding.Values["tags"]!).ToArray());
    }

    [TestMethod]
    public void Format_WritesRecordsInShapeOrderWithBlockScalars()
    {
        var placeholder = new ComponentPlaceholder(
            "record",
            "Record",
            PlaceholderValueKind.Record,
            false,
            [
                new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, []),
                new PlaceholderField("schema", null, PlaceholderValueKind.Text, true, false, []),
                new PlaceholderField("count", null, PlaceholderValueKind.Number, false, false, []),
                new PlaceholderField("cached", null, PlaceholderValueKind.Boolean, false, false, []),
                new PlaceholderField("tags", null, PlaceholderValueKind.Text, false, true, [])
            ]);
        var value = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = "Order",
            ["schema"] = "CREATE TABLE orders (\n  id uuid\n);\n",
            ["count"] = 7m,
            ["cached"] = true,
            ["tags"] = new object?[] { "a", "b" }
        };

        Assert.AreEqual(
            "name: Order\n"
            + "schema: |\n"
            + "  CREATE TABLE orders (\n"
            + "    id uuid\n"
            + "  );\n"
            + "count: 7\n"
            + "cached: true\n"
            + "tags:\n"
            + "  - a\n"
            + "  - b\n",
            Format(value, placeholder));

        var formatted = Format(value, placeholder);
        Assert.AreEqual(formatted, NormalizeForDisplay(formatted, placeholder));
    }

    [TestMethod]
    public void FormatAndBind_RoundTripsStructuredValues()
    {
        var placeholder = Entities();
        var raw = Format(
            new object?[]
            {
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = "Order",
                    ["table"] = "orders",
                    ["count"] = 7m,
                    ["cached"] = true,
                    ["tags"] = new object?[] { "a", "b" }
                }
            },
            placeholder);

        var binding = Bind(
            new Dictionary<string, string> { ["entities"] = raw }, [Entities()]);

        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        var entity = (IReadOnlyDictionary<string, object?>)((IReadOnlyList<object?>)binding.Values["entities"]!)[0]!;
        Assert.AreEqual("Order", entity["name"]);
        Assert.AreEqual(7m, entity["count"]);
        Assert.AreEqual(true, entity["cached"]);
    }

    [TestMethod]
    public void Bind_AllowsEmptyTextValues()
    {
        var text = Bind(
            new Dictionary<string, string> { ["namespace"] = "" },
            [new ComponentPlaceholder("namespace", "Namespace", PlaceholderValueKind.Text, false, [])]);
        Assert.AreEqual(0, text.Errors.Count);
        Assert.AreEqual("", text.Values["namespace"]);

        var manyPlaceholder = new ComponentPlaceholder("tags", "Tags", PlaceholderValueKind.Text, true, []);
        var many = Bind(
            new Dictionary<string, string> { ["tags"] = "" },
            [manyPlaceholder]);
        Assert.AreEqual(0, many.Errors.Count);
        Assert.AreEqual(0, ((IReadOnlyList<string>)many.Values["tags"]!).Count);
    }

    [TestMethod]
    public void Bind_DoesNotInferTypesFromYaml()
    {
        var number = new ComponentPlaceholder(
            "count", "Count", PlaceholderValueKind.Number, false, []);
        var quoted = Bind(
            new Dictionary<string, string> { ["count"] = "\"7\"" }, [number]);
        StringAssert.Contains(string.Join(" ", quoted.Errors), "placeholders[\"count\"]: expected a number.");

        var tagged = Bind(
            new Dictionary<string, string> { ["count"] = "!!str 7" }, [number]);
        StringAssert.Contains(string.Join(" ", tagged.Errors), "placeholders[\"count\"]: expected a number.");

        var boolean = new ComponentPlaceholder(
            "enabled", "Enabled", PlaceholderValueKind.Boolean, false, []);
        var yes = Bind(
            new Dictionary<string, string> { ["enabled"] = "yes" }, [boolean]);
        StringAssert.Contains(string.Join(" ", yes.Errors), "placeholders[\"enabled\"]: expected a boolean.");

        var text = Bind(
            new Dictionary<string, string> { ["enabled"] = "yes" },
            [new ComponentPlaceholder("enabled", "Enabled", PlaceholderValueKind.Text, false, [])]);
        Assert.AreEqual("yes", text.Values["enabled"]);
    }

    [TestMethod]
    public void Format_PreservesLeadingIndentationWithAnIndicator()
    {
        Assert.AreEqual(
            "|2-\n      internal void X();\n      internal void Y();\n",
            Format("    internal void X();\n    internal void Y();", TextPlaceholder()));

        var formatted = Format(
            "    internal void X();\n    internal void Y();", TextPlaceholder());
        Assert.AreEqual(formatted, NormalizeForDisplay(formatted, TextPlaceholder()));
    }

    [TestMethod]
    public void Bind_RejectsYamlAliasesAndCycles()
    {
        var placeholder = new ComponentPlaceholder("tags", "Tags", PlaceholderValueKind.Text, true, []);
        var binding = Bind(
            new Dictionary<string, string> { ["tags"] = "&x [*x]" },
            [placeholder]);

        StringAssert.Contains(string.Join(" ", binding.Errors), "YAML aliases are not supported.");
    }

    [TestMethod]
    public void Format_QuotesKeysThatYamlWouldMisread()
    {
        var placeholder = new ComponentPlaceholder(
            "record",
            "Record",
            PlaceholderValueKind.Record,
            false,
            [new PlaceholderField("true", null, PlaceholderValueKind.Text, true, false, [])]);
        var value = new Dictionary<string, object?>(StringComparer.Ordinal) { ["true"] = "yes" };

        var yaml = Format(value, placeholder);
        Assert.AreEqual("\"true\": \"yes\"\n", yaml);

        var binding = Bind(
            new Dictionary<string, string> { ["record"] = yaml },
            [placeholder]);
        Assert.AreEqual(0, binding.Errors.Count, string.Join(" | ", binding.Errors));
        Assert.AreEqual("yes", ((IReadOnlyDictionary<string, object?>)binding.Values["record"]!)["true"]);
    }

    private static readonly YamlPlaceholderValueFormat Yaml = new();
    private static readonly PlaceholderValueBinder Binder = new();

    private static PlaceholderBinding Bind(
        IReadOnlyDictionary<string, string> rawValues,
        IReadOnlyList<ComponentPlaceholder> placeholders)
    {
        var parsed = new Dictionary<string, object?>(StringComparer.Ordinal);
        var errors = new List<string>();
        foreach (var (placeholderId, raw) in rawValues)
        {
            if (raw.TrimStart('\uFEFF').Length == 0)
            {
                parsed[placeholderId] = new ParsedScalar(string.Empty, IsPlain: false, IsNull: false);
                continue;
            }

            if (!Yaml.TryParse(raw, $"placeholders[\"{placeholderId}\"]", out var value, out var parseErrors))
            {
                errors.AddRange(parseErrors);
                continue;
            }

            parsed[placeholderId] = value;
        }

        var binding = Binder.Bind(placeholders, parsed);
        return new PlaceholderBinding(binding.Values, errors.Concat(binding.Errors).ToArray());
    }

    private static string NormalizeForDisplay(string content, ComponentPlaceholder placeholder)
    {
        if (!Yaml.TryParse(content, "value", out var parsed, out _))
        {
            return content;
        }

        var binding = Binder.Bind(
            [placeholder],
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["value"] = parsed });
        return binding.IsValid ? Yaml.Format(binding.Values["value"], placeholder) : content;
    }

    private static string Format(object? value, ComponentPlaceholder placeholder) =>
        Yaml.Format(value, placeholder);

    private static ComponentPlaceholder TextPlaceholder() =>
        new("value", "Value", PlaceholderValueKind.Text, false, []);

    private static ComponentPlaceholder Entities() => new(
        "entities",
        "Entities",
        PlaceholderValueKind.Record,
        Many: true,
        [
            new PlaceholderField("name", null, PlaceholderValueKind.Text, Required: true, Many: false, []),
            new PlaceholderField("table", null, PlaceholderValueKind.Text, Required: true, Many: false, []),
            new PlaceholderField("count", null, PlaceholderValueKind.Number, Required: false, Many: false, []),
            new PlaceholderField("cached", null, PlaceholderValueKind.Boolean, Required: false, Many: false, []),
            new PlaceholderField("tags", null, PlaceholderValueKind.Text, Required: false, Many: true, [])
        ]);
}

using Codewise.Infrastructure.Development;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class PlaceholderValueStoreTests
{
    private string? _root;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "codewise-values-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (_root is not null && Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [TestMethod]
    public void RecordWithFileField_WritesDocumentAndSidecar()
    {
        var (store, componentType, key) = CreateStore();
        var placeholder = new ComponentPlaceholder(
            "entity", "Entity", PlaceholderValueKind.Record, false,
            [
                new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, []),
                new PlaceholderField("schema", null, PlaceholderValueKind.File, true, false, []),
                new PlaceholderField("tags", null, PlaceholderValueKind.Text, false, true, [])
            ]);

        var asset = store.Save(
            key,
            placeholder,
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["name"] = "Order",
                ["schema"] = "CREATE TABLE orders (id uuid);",
                ["tags"] = new object?[] { "read", "write" }
            });

        var documentPath = Path.Combine(
            _root!, "modules", "frontend", "layers", "infrastructure", "componenttypes",
            "http-client", "components", "http-client", "placeholdervalues", "entity.json");
        Assert.IsTrue(File.Exists(documentPath));
        var json = File.ReadAllText(documentPath);
        StringAssert.Contains(json, "\"id\": \"entity\"");
        StringAssert.Contains(json, "\"schema\"");
        StringAssert.Contains(json, "\"value\": \"file\"");
        StringAssert.Contains(json, "\"index\": \"0\"");

        var filePath = Path.Combine(
            Path.GetDirectoryName(documentPath)!, "file", "entity-schema-0.txt");
        Assert.IsTrue(File.Exists(filePath));
        Assert.AreEqual("CREATE TABLE orders (id uuid);", File.ReadAllText(filePath));

        var read = store.Read(key, placeholder);
        Assert.IsNotNull(read);
        var value = (IReadOnlyDictionary<string, object?>)read.Value!;
        Assert.AreEqual("Order", value["name"]);
        Assert.AreEqual("CREATE TABLE orders (id uuid);", value["schema"]);
        CollectionAssert.AreEqual(
            new object?[] { "read", "write" },
            ((IReadOnlyList<object?>)value["tags"]!).ToArray());
        Assert.AreEqual(asset.Sha256, read.Sha256);
    }

    [TestMethod]
    public void TopLevelFile_WritesMarkerAndSidecar()
    {
        var (store, componentType, key) = CreateStore("readme");
        var placeholder = new ComponentPlaceholder(
            "readme", "Readme", PlaceholderValueKind.File, false, []);

        store.Save(key, placeholder, "line one\nline two");

        var directory = Path.Combine(
            _root!, "modules", "frontend", "layers", "infrastructure", "componenttypes",
            "http-client", "components", "http-client", "placeholdervalues");
        StringAssert.Contains(
            File.ReadAllText(Path.Combine(directory, "readme.json")),
            "\"value\": \"file\"");
        Assert.AreEqual(
            "line one\nline two",
            File.ReadAllText(Path.Combine(directory, "file", "readme-0.txt")));

        var read = store.Read(key, placeholder);
        Assert.AreEqual("line one\nline two", read!.Value);
    }

    [TestMethod]
    public void Store_RejectsNestedRecordValues()
    {
        var (store, componentType, key) = CreateStore();
        var placeholder = new ComponentPlaceholder(
            "entity", "Entity", PlaceholderValueKind.Record, false,
            [
                new PlaceholderField(
                    "key", null, PlaceholderValueKind.Record, true, false,
                    [
                        new PlaceholderField("name", null, PlaceholderValueKind.Text, true, false, [])
                    ])
            ]);

        Assert.Throws<InvalidOperationException>(() => store.Save(
            key,
            placeholder,
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["key"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = "id"
                }
            }));
    }

    [TestMethod]
    public void CapabilitySlotOwner_UsesConventionalDirectoryAndSupportsMultilineFile()
    {
        var dataRoot = Path.Combine(_root!, "data");
        var store = new PlaceholderValueStore(Path.Combine(_root!, "specifications"), dataRoot);
        var key = PlaceholderValueKey.Create("frontend", "seed", "main", "content");
        var placeholder = new ComponentPlaceholder(
            "content", "Content", PlaceholderValueKind.File, false, []);

        var asset = store.Save(key, placeholder, "line one\nline two\n");

        var valueDirectory = Path.Combine(
            dataRoot, "architectures", "frontend", "capability-types", "seed",
            "slots", "main", "placeholdervalues");
        Assert.IsTrue(File.Exists(Path.Combine(valueDirectory, "content.json")));
        Assert.AreEqual(
            "line one\nline two\n",
            File.ReadAllText(Path.Combine(valueDirectory, "file", "content-0.txt")));
        Assert.AreEqual(
            "line one\nline two\n",
            store.Read(key, placeholder)!.Value);
        Assert.AreEqual(asset.Sha256, store.Read(key, placeholder)!.Sha256);

        store.Delete(key);
        Assert.IsFalse(File.Exists(Path.Combine(valueDirectory, "content.json")));
        Assert.IsFalse(File.Exists(Path.Combine(valueDirectory, "file", "content-0.txt")));
    }

    [TestMethod]
    public void SameValueAndDeclaration_ProduceSameHashForComponentAndSlot()
    {
        var dataRoot = Path.Combine(_root!, "data");
        var store = new PlaceholderValueStore(Path.Combine(_root!, "specifications"), dataRoot);
        var placeholder = new ComponentPlaceholder(
            "content", "Content", PlaceholderValueKind.File, false, []);
        var componentKey = PlaceholderValueKey.Create(
            ComponentKey.Create("frontend", "infrastructure", "http-client", "http-client"),
            ComponentTypeKey.Create("frontend", "infrastructure", "http-client"),
            "content");
        var slotKey = PlaceholderValueKey.Create("frontend", "seed", "main", "content");

        var component = store.Save(componentKey, placeholder, "line one\nline two");
        var slot = store.Save(slotKey, placeholder, "line one\nline two");

        Assert.AreEqual(component.Sha256, slot.Sha256);
    }

    private (PlaceholderValueStore Store, ComponentTypeKey ComponentType, PlaceholderValueKey Key)
        CreateStore(string placeholderId = "entity")
    {
        var componentType = ComponentTypeKey.Create(
            "frontend", "infrastructure", "http-client");
        var key = PlaceholderValueKey.Create(
            ComponentKey.Create("frontend", "infrastructure", "http-client", "http-client"), placeholderId);
        return (new PlaceholderValueStore(_root!), componentType, key);
    }
}

using Codewise.Infrastructure.Recipes;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class RecipePlanTests
{
    private string? _root;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "codewise-recipes-" + Guid.NewGuid().ToString("N"));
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
    public void Store_RoundTripsWorkspaceLevelRecipeAcrossModules()
    {
        var store = new FileSystemRecipeStore(_root!);
        var recipe = new Recipe(
            "user-authentication",
            RecipeState.Pending,
            [
                new RecipeCapability(
                    "backend",
                    RecipeAction.Add,
                    "password-login",
                    "api",
                    "Password login",
                    [
                        new RecipeComponent(
                            "login-endpoint",
                            RecipeAction.Add,
                            "auth",
                            slotId: "request-dto")
                    ]),
                new RecipeCapability(
                    "frontend",
                    RecipeAction.Add,
                    "login-page",
                    "page",
                    "Login page",
                    [
                        new RecipeComponent(
                            "login-page",
                            RecipeAction.Update,
                            "auth",
                            layerId: "presentation",
                            componentTypeId: "page")
                    ])
            ]);

        store.Save(recipe);

        var path = Path.Combine(_root!, "recipes", "user-authentication.json");
        Assert.IsTrue(File.Exists(path));
        var json = File.ReadAllText(path);
        StringAssert.Contains(json, "\"state\": \"pending\"");
        StringAssert.Contains(json, "\"module\": \"frontend\"");

        var reloaded = store.Find("user-authentication");
        Assert.IsNotNull(reloaded);
        Assert.AreEqual(recipe.State, reloaded!.State);
        Assert.AreEqual(2, reloaded.Capabilities.Count);
        Assert.AreEqual("frontend", reloaded.Capabilities[1].Module);
        Assert.AreEqual("layer-presentation", reloaded.Capabilities[1].Components[0].Placement);

        var summaries = new GetRecipes(store).Execute(new GetRecipesRequest("auth"));
        Assert.AreEqual(1, summaries.Count);
        Assert.AreEqual(2, summaries[0].CapabilityCount);
        Assert.AreEqual(2, summaries[0].ComponentCount);
        CollectionAssert.AreEquivalent(
            new[] { "backend", "frontend" },
            summaries[0].Modules.ToArray());
    }

    [TestMethod]
    public void SetRecipeState_PersistsAndUpdatesState()
    {
        var store = new FileSystemRecipeStore(_root!);
        var modules = TestArchitecture.CreateMemoryRepository();
        var values = new PlaceholderValueStore(
            Path.Combine(_root!, "specifications"), _root!);
        var format = new JsonPlaceholderValueFormat();
        var binder = new PlaceholderValueBinder();
        store.Save(new Recipe("plan", RecipeState.Pending));
        var setState = new SetRecipeState(store, modules, values, format, binder);

        var details = setState.Execute(new SetRecipeStateRequest("plan", "done"));

        Assert.AreEqual("done", details.State);
        Assert.AreEqual(RecipeState.Done, store.Find("plan")!.State);
    }

    [TestMethod]
    public void CheckRecipe_ReportsValidNewCapabilityAndMissingTargets()
    {
        var store = new FileSystemRecipeStore(_root!);
        var modules = TestArchitecture.CreateMemoryRepository();
        var values = new PlaceholderValueStore(
            Path.Combine(_root!, "specifications"), _root!);
        var format = new JsonPlaceholderValueFormat();
        var binder = new PlaceholderValueBinder();
        var save = new SaveRecipe(store, modules, values, format, binder);
        var check = new CheckRecipe(store, modules, values);

        save.Execute(new SaveRecipeRequest(
            "new-capability",
            new RecipeUpdateRequest(
                "New capability",
                "pending",
                [
                    new RecipeCapabilityUpdateRequest(
                        "module",
                        "add",
                        "audit-access",
                        "Audit access",
                        "repository-access",
                        [
                            new RecipeComponentUpdateRequest(
                                "add",
                                "audit-repository",
                                "Audit repository",
                                "boundary",
                                "repository")
                        ])
                ])));

        var valid = check.Execute(new CheckRecipeRequest("new-capability"));
        Assert.IsTrue(valid.IsValid, string.Join(" | ", valid.Issues.Select(issue => issue.Message)));
        Assert.AreEqual(2, valid.Items.Count);
        Assert.IsTrue(valid.Items.All(item => item.Status == "create"));

        save.Execute(new SaveRecipeRequest(
            "invalid-plan",
            new RecipeUpdateRequest(
                "Invalid",
                "pending",
                [
                    new RecipeCapabilityUpdateRequest(
                        "missing-module",
                        "add",
                        "profile",
                        null,
                        "api",
                        []),
                    new RecipeCapabilityUpdateRequest(
                        "module",
                        "update",
                        "missing-capability",
                        null,
                        "repository-access",
                        [
                            new RecipeComponentUpdateRequest(
                                "update",
                                "user-repository",
                                null,
                                "missing-boundary",
                                "repository")
                        ])
                ])));

        var invalid = check.Execute(new CheckRecipeRequest("invalid-plan"));
        Assert.IsFalse(invalid.IsValid);
        Assert.IsTrue(invalid.Issues.Any(issue => issue.Message.Contains("missing-module")));
        Assert.IsTrue(invalid.Issues.Any(issue => issue.Message.Contains("missing-boundary")));
        Assert.IsTrue(invalid.Issues.Any(issue => issue.Message.Contains("Capability does not exist")));
    }

    [TestMethod]
    public void RecipePlaceholderValue_UsesSharedStoreAndKeepsHashReference()
    {
        var store = new FileSystemRecipeStore(_root!);
        var modules = TestArchitecture.CreateMemoryRepository();
        var values = new PlaceholderValueStore(
            Path.Combine(_root!, "specifications"), _root!);
        var format = new JsonPlaceholderValueFormat();
        var binder = new PlaceholderValueBinder();
        var save = new SaveRecipe(store, modules, values, format, binder);
        var getRecipe = new GetRecipe(store, modules, values, format, binder);
        var setValue = new SetRecipePlaceholderValue(store, modules, values, format, binder);
        var getValue = new GetRecipePlaceholderValue(store, modules, values, format);

        save.Execute(new SaveRecipeRequest(
            "profile-access",
            new RecipeUpdateRequest(
                "Profile access",
                "pending",
                [
                    new RecipeCapabilityUpdateRequest(
                        "module",
                        "add",
                        "profile",
                        "Profile",
                        "repository-access",
                        [
                            new RecipeComponentUpdateRequest(
                                "add",
                                "profile-repository",
                                null,
                                "boundary",
                                "repository")
                        ])
                ])));

        var written = setValue.Execute(new SetRecipePlaceholderValueRequest(
            "profile-access",
            "module",
            "repository-access",
            "profile",
            "profile-repository",
            "db-connection",
            new SpecificationUpdate("\"Acme\"", null)));

        var documentPath = Path.Combine(
            _root!,
            "recipes",
            "profile-access",
            "modules",
            "module",
            "boundaries",
            "boundary",
            "components",
            "slot-repository",
            "profile-repository",
            "placeholdervalues",
            "db-connection.json");
        Assert.IsTrue(File.Exists(documentPath));
        StringAssert.Contains(File.ReadAllText(documentPath), "\"id\": \"db-connection\"");

        var read = getValue.Execute(new GetRecipePlaceholderValueRequest(
            "profile-access", "module", "repository-access", "profile", "profile-repository", "db-connection"));
        Assert.IsNotNull(read);
        Assert.AreEqual(written.Sha256, read!.Sha256);
        Assert.AreEqual(written.Content, read.Content);

        var details = getRecipe.Execute(new GetRecipeRequest("profile-access"));
        var tracked = details.Capabilities.Single().Components.Single()
            .PlaceholderValues.Single(value => value.Id == "db-connection");
        Assert.AreEqual(written.Sha256, tracked.Sha256);

        // Saving the plan without placeholderValues preserves the stored reference.
        save.Execute(new SaveRecipeRequest(
            "profile-access",
            new RecipeUpdateRequest(
                "Profile access",
                "in-progress",
                [
                    new RecipeCapabilityUpdateRequest(
                        "module",
                        "add",
                        "profile",
                        "Profile",
                        "repository-access",
                        [
                            new RecipeComponentUpdateRequest(
                                "add",
                                "profile-repository",
                                null,
                                "boundary",
                                "repository")
                        ])
                ])));
        Assert.AreEqual(
            written.Sha256,
            store.Find("profile-access")!.Capabilities.Single().Components.Single()
                .PlaceholderValues.Single().Sha256);

        Assert.Throws<SpecificationAssetConflictException>(() =>
            setValue.Execute(new SetRecipePlaceholderValueRequest(
                "profile-access",
                "module",
                "repository-access",
                "profile",
                "profile-repository",
                "db-connection",
                new SpecificationUpdate("\"Other\"", "0000000000000000000000000000000000000000000000000000000000000000"))));
    }

    [TestMethod]
    public void RecipeSpecification_UsesUnifiedSpecificationKeyAndStore()
    {
        var dataDirectory = Path.Combine(_root!, ".codewise");
        var specifications = new ModelItemSpecificationStore(
            _root!, Path.Combine(dataDirectory, "specifications"));
        var get = new GetSpecification(specifications);
        var set = new SetSpecification(specifications);
        var key = RecipeKey.Create("user-authentication").ToStorageKey();

        Assert.AreEqual("@RECIPES/user-authentication", key);
        Assert.IsTrue(set.Execute(new SetSpecificationRequest(
            key, new SpecificationUpdate("# Authentication\n", null))).IsSuccess);
        var first = get.Execute(new GetSpecificationRequest(key)).Value!;
        Assert.AreEqual("# Authentication\n", first.Content);
        Assert.IsTrue(File.Exists(Path.Combine(
            dataDirectory, "specifications", "recipes", "user-authentication.md")));

        var updated = set.Execute(new SetSpecificationRequest(
            key,
            new SpecificationUpdate("# Authentication\n\nImproved.\n", first.Sha256)));
        Assert.IsTrue(updated.IsSuccess);
        var stale = set.Execute(new SetSpecificationRequest(
            key,
            new SpecificationUpdate("# Authentication\n", first.Sha256)));
        Assert.IsFalse(stale.IsSuccess);
        Assert.AreEqual("conflict", stale.Error!.Subject);
    }
}

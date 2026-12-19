using System.Reflection;
using System.Text.RegularExpressions;
using DomainModule = Codewise.Model.ArchitectureModel.Module;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class OnionArchitectureTests
{
    [TestMethod]
    public void ModelAndApplicationDoNotReferenceInfrastructureTechnologies()
    {
        AssertNoTechnologyReferences(typeof(DomainModule).Assembly);
        AssertNoTechnologyReferences(typeof(GetArchitectureModel).Assembly);
    }

    [TestMethod]
    public void StoragePortsAddressAssetsByIdentityNotPaths()
    {
        Type[] storagePorts = [typeof(IModelItemSpecificationStore), typeof(IComponentTypeTemplateStore), typeof(IComponentTypeSampleStore), typeof(IPlaceholderValueStore)];
        string[] pathParameters = ["path", "relativePath", "resolvedPath", "storageKey"];
        foreach (var port in storagePorts)
        {
            foreach (var method in port.GetMethods())
            {
                var offending = method.GetParameters()
                    .Where(parameter => pathParameters.Contains(parameter.Name, StringComparer.OrdinalIgnoreCase)
                        && parameter.ParameterType == typeof(string))
                    .Select(parameter => $"{port.Name}.{method.Name}({parameter.Name})")
                    .ToArray();
                CollectionAssert.AreEqual(
                    Array.Empty<string>(), offending,
                    "Storage ports must be addressed by model identity, not paths.");
            }
        }
    }

    [TestMethod]
    public void SharedContractsOnlyContainOutboundPortPayloads()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var contracts = Directory.GetFiles(Path.Combine(applicationRoot, "Shared", "Contracts"), "*.cs");
        var portsText = string.Join(
            Environment.NewLine,
            Directory.GetFiles(Path.Combine(applicationRoot, "Shared", "Ports"), "*.cs")
                .Select(File.ReadAllText));

        var declaredNames = contracts.SelectMany(PublicTypeNames).ToArray();
        var contractText = string.Join(Environment.NewLine, contracts.Select(File.ReadAllText));
        var misplaced = declaredNames
            .Where(name => !portsText.Contains(name, StringComparison.Ordinal))
            // A nested payload may be referenced only by another shared payload type.
            .Where(name => CountOccurrences(contractText, name) <= 1)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), misplaced,
            "Shared/Contracts holds only payloads consumed by outbound ports; use-case contracts belong to their use case.");
    }

    [TestMethod]
    public void UseCaseFilesAreFlatDirectlyUnderTheirBoundary()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var violations = new List<string>();
        foreach (var boundary in Directory.GetDirectories(applicationRoot))
        {
            var boundaryName = Path.GetFileName(boundary);
            if (boundaryName is "Shared" or "bin" or "obj")
            {
                continue;
            }

            var useCases = Path.Combine(boundary, "Usecases");
            if (!Directory.Exists(useCases))
            {
                continue;
            }

            foreach (var directory in Directory.GetDirectories(useCases))
            {
                violations.Add(
                    $"{boundaryName}/{Path.GetFileName(directory)}: use cases must be flat in the Usecases folder.");
            }

            foreach (var file in Directory.GetFiles(useCases, "*.cs"))
            {
                var name = Path.GetFileName(file);
                if (name.StartsWith('I') && File.ReadAllText(file).Contains("interface ", StringComparison.Ordinal))
                {
                    violations.Add($"{boundaryName}/{name}: use-case interfaces are not allowed.");
                }

                if (name.Contains("Dto", StringComparison.Ordinal))
                {
                    violations.Add($"{boundaryName}/{name}: contracts must not use a Dto suffix.");
                }

                if (name.EndsWith("Contracts.cs", StringComparison.Ordinal))
                {
                    violations.Add(
                        $"{boundaryName}/{name}: use-case contracts are inline; do not add *Contracts.cs files.");
                }
            }
        }

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            violations.OrderBy(entry => entry, StringComparer.Ordinal).ToArray(),
            string.Join(Environment.NewLine, violations));
    }

    [TestMethod]
    public void BoundaryContractsLiveInContractsFoldersOneTypePerFile()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var separator = Path.DirectorySeparatorChar;
        var violations = new List<string>();
        var files = Directory.GetFiles(applicationRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}")
                && !path.Contains($"{separator}bin{separator}")
                && !path.Contains($"{separator}Shared{separator}Contracts{separator}"));

        foreach (var path in files)
        {
            var relative = Path.GetRelativePath(applicationRoot, path);
            var fileName = Path.GetFileName(path);
            var directory = Path.GetDirectoryName(relative) ?? string.Empty;
            if (fileName.EndsWith("Contracts.cs", StringComparison.Ordinal))
            {
                violations.Add($"{relative}: use-case contracts are inline; do not add *Contracts.cs files.");
            }

            if (fileName.Contains("Dto", StringComparison.Ordinal))
            {
                violations.Add($"{relative}: contracts must not use a Dto suffix.");
            }

            var isBoundaryContractsFolder = directory
                .Split(separator, StringSplitOptions.RemoveEmptyEntries)
                .Contains("Contracts", StringComparer.Ordinal);
            if (!isBoundaryContractsFolder)
            {
                continue;
            }

            var publicTypes = PublicTypeNames(path).ToArray();
            if (publicTypes.Length != 1)
            {
                violations.Add(
                    $"{relative}: a boundary contract file must declare exactly one public type.");
            }
        }

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            violations.OrderBy(entry => entry, StringComparer.Ordinal).ToArray(),
            string.Join(Environment.NewLine, violations));
    }

    [TestMethod]
    public void UseCasesExposeOnlyExecuteAndDefineNoInboundInterfaces()
    {
        var application = typeof(GetArchitectureModel).Assembly;
        static bool IsUseCaseNamespace(Type type) =>
            type.Namespace?.EndsWith(".Usecases", StringComparison.Ordinal) == true;

        var interfaces = application.GetExportedTypes()
            .Where(IsUseCaseNamespace)
            .Where(type => type.IsInterface)
            .Select(type => type.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        CollectionAssert.AreEqual(
            Array.Empty<string>(), interfaces,
            "Use cases depend on their concrete class; do not add inbound use-case interfaces.");

        var extraMethods = application.GetExportedTypes()
            .Where(IsUseCaseNamespace)
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type =>
            {
                var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (!methods.Any(method => method.Name == "Execute"))
                {
                    return Array.Empty<string>();
                }

                return methods
                    .Where(method => method.Name != "Execute")
                    .Select(method => $"{type.Name}.{method.Name}");
            })
            .OrderBy(entry => entry, StringComparer.Ordinal)
            .ToArray();
        CollectionAssert.AreEqual(
            Array.Empty<string>(), extraMethods,
            "A use case exposes exactly one public Execute method; split multi-method managers.");
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal);
             index >= 0;
             index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static IEnumerable<string> PublicTypeNames(string path) =>
        DeclaredNames(path, "record", "class", "interface", "enum");

    private static IEnumerable<string> DeclaredNames(string path, params string[] keywords)
    {
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (!line.StartsWith("public ", StringComparison.Ordinal))
            {
                continue;
            }

            var tokens = line.Split([' ', '(', ':', '<'], StringSplitOptions.RemoveEmptyEntries);
            var keywordIndex = Array.FindIndex(tokens, token => keywords.Contains(token, StringComparer.Ordinal));
            if (keywordIndex >= 0 && keywordIndex + 1 < tokens.Length)
            {
                yield return tokens[keywordIndex + 1];
            }
        }
    }

    [TestMethod]
    public void ModelTypesLiveInBoundaryNamespaces()
    {
        string[] allowed =
        [
            "Codewise.Model.ArchitectureModel",
            "Codewise.Model.BoundaryCatalog",
            "Codewise.Model.WorkspaceModel",
            "Codewise.Model.Shared"
        ];

        var misplaced = typeof(DomainModule).Assembly.GetExportedTypes()
            .Where(type => !allowed.Contains(type.Namespace ?? string.Empty, StringComparer.Ordinal))
            .Select(type => type.FullName)
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), misplaced,
            "Every model type must belong to ArchitectureModel, BoundaryCatalog, WorkspaceModel, or Shared.");
    }

    [TestMethod]
    public void ModelNamespacesOnlyReferenceAncestorsAndShared()
    {
        var modelRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Model");
        var violations = new List<string>();

        foreach (var path in Directory.GetFiles(
            Path.Combine(modelRoot, "ArchitectureModel"), "*.cs", SearchOption.AllDirectories))
        {
            if (File.ReadAllText(path).Contains(
                "using Codewise.Model.WorkspaceModel;", StringComparison.Ordinal))
            {
                violations.Add($"{Path.GetRelativePath(modelRoot, path)}: ArchitectureModel cannot reference WorkspaceModel.");
            }
        }

        foreach (var path in Directory.GetFiles(
            Path.Combine(modelRoot, "Shared"), "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(path);
            if (text.Contains("using Codewise.Model.ArchitectureModel;", StringComparison.Ordinal)
                || text.Contains("using Codewise.Model.WorkspaceModel;", StringComparison.Ordinal))
            {
                violations.Add($"{Path.GetRelativePath(modelRoot, path)}: Shared cannot reference another model boundary.");
            }
        }

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            violations.OrderBy(entry => entry, StringComparer.Ordinal).ToArray(),
            string.Join(Environment.NewLine, violations));
    }

    [TestMethod]
    public void ApplicationTypesLiveInRoleNamespaces()
    {
        static bool IsAllowed(string? name) =>
            name is "Codewise.Application.Shared.Contracts"
                or "Codewise.Application.Shared.Ports"
                or "Codewise.Application.Shared.Usecases"
            || (name is not null
                && name.StartsWith("Codewise.Application.", StringComparison.Ordinal)
                && (name.EndsWith(".Usecases", StringComparison.Ordinal)
                    || name.EndsWith(".Contracts", StringComparison.Ordinal)
                    || name.EndsWith(".Ports", StringComparison.Ordinal)));

        var misplaced = typeof(GetArchitectureModel).Assembly.GetExportedTypes()
            .Where(type => !IsAllowed(type.Namespace))
            .Select(type => type.FullName)
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), misplaced,
            "Every application type must belong to exactly one boundary role namespace.");
    }

    [TestMethod]
    public void ApplicationBoundariesDoNotReferenceSiblingTypes()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var files = Directory.GetFiles(applicationRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToArray();

        var owners = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var path in files)
        {
            var boundary = Path.GetRelativePath(applicationRoot, path)
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)[0];
            if (boundary == "Shared")
            {
                continue;
            }

            foreach (var name in PublicTypeNames(path))
            {
                if (!owners.TryGetValue(name, out var set))
                {
                    owners[name] = set = new HashSet<string>(StringComparer.Ordinal);
                }

                set.Add(boundary);
            }
        }

        var violations = new List<string>();
        foreach (var path in files)
        {
            var relative = Path.GetRelativePath(applicationRoot, path);
            var boundary = relative
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)[0];
            if (boundary == "Shared")
            {
                continue;
            }

            var text = File.ReadAllText(path);
            foreach (var (name, boundaries) in owners)
            {
                if (boundaries.Contains(boundary))
                {
                    continue;
                }

                if (Regex.IsMatch(text, $@"(?<![\w.]){Regex.Escape(name)}(?![\w])"))
                {
                    violations.Add(
                        $"{relative} [{boundary}] references {name} from {string.Join(", ", boundaries)}.");
                }
            }
        }

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            violations.OrderBy(entry => entry, StringComparer.Ordinal).ToArray(),
            string.Join(Environment.NewLine, violations));
    }

    [TestMethod]
    public void OutboundPortsAreImplementedByAnAdapter()
    {
        var application = typeof(GetArchitectureModel).Assembly;
        var infrastructure = typeof(JsonArchitectureRepository).Assembly;
        var delivery = typeof(Codewise.Cli.CodewiseServices).Assembly;
        var adapters = infrastructure.GetExportedTypes()
            .Concat(delivery.GetExportedTypes())
            .Where(type => !type.IsAbstract && !type.IsInterface)
            .ToArray();
        var ports = application.GetExportedTypes()
            .Where(type => type.IsInterface
                && (type.Namespace == "Codewise.Application.Shared.Ports"
                    || type.Namespace?.EndsWith(".Ports", StringComparison.Ordinal) == true))
            .ToArray();

        Assert.IsTrue(ports.Length > 0);
        foreach (var port in ports)
        {
            Assert.IsTrue(
                adapters.Any(port.IsAssignableFrom),
                $"{port.Name} must be implemented by an Infrastructure or delivery adapter.");
        }
    }

    [TestMethod]
    public void ApplicationDoesNotReferenceInfrastructureTechnologies()
    {
        AssertNoTechnologyReferences(typeof(DomainModule).Assembly);
        AssertNoTechnologyReferences(typeof(GetArchitectureModel).Assembly);
    }

    [TestMethod]
    public void ProjectReferencesPointInward()
    {
        var modelReferences = ReferencedAssemblyNames(typeof(DomainModule).Assembly);
        var applicationReferences = ReferencedAssemblyNames(typeof(GetArchitectureModel).Assembly);
        var infrastructureReferences = ReferencedAssemblyNames(typeof(JsonArchitectureRepository).Assembly);

        Assert.IsFalse(modelReferences.Contains("Codewise.Application", StringComparer.Ordinal));
        Assert.IsFalse(modelReferences.Contains("Codewise.Infrastructure", StringComparer.Ordinal));
        Assert.IsFalse(applicationReferences.Contains("Codewise.Infrastructure", StringComparer.Ordinal));
        Assert.IsFalse(applicationReferences.Contains("Codewise.Cli", StringComparer.Ordinal));
        CollectionAssert.Contains(applicationReferences.ToArray(), "Codewise.Model");
        CollectionAssert.Contains(infrastructureReferences.ToArray(), "Codewise.Application");
        CollectionAssert.Contains(infrastructureReferences.ToArray(), "Codewise.Model");
        Assert.IsFalse(infrastructureReferences.Contains("Codewise.Cli", StringComparer.Ordinal));
    }

    [TestMethod]
    public void DomainAggregateExposesOnlyReadOnlyCollectionsAndPrivateIdentitySetters()
    {
        var modelTypes = typeof(DomainModule).Assembly.GetExportedTypes();
        var mutableCollections = modelTypes
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => IsMutableCollection(property.PropertyType))
                .Select(property => $"{type.Name}.{property.Name}"))
            .ToArray();
        CollectionAssert.AreEqual(
            Array.Empty<string>(), mutableCollections,
            "Aggregate collections must be exposed as read-only views.");

        var writableIdentity = modelTypes
            .Where(type => typeof(DomainEntity).IsAssignableFrom(type))
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.Name is "Id" or "Name")
                .Where(property => property.SetMethod is { IsPublic: true })
                .Select(property => $"{type.Name}.{property.Name}"))
            .ToArray();
        CollectionAssert.AreEqual(
            Array.Empty<string>(), writableIdentity,
            "Identity must be changed through aggregate behavior, not public setters.");
    }

    [TestMethod]
    public void AggregateBypassMutatorsAreNotPublic()
    {
        var bypasses = new[]
        {
            (typeof(DomainModule), "AddCapabilityType"),
            (typeof(Layer), "AddComponentType"),
            (typeof(ComponentType), "Update"),
            (typeof(ComponentType), "SetFilePathTemplate"),
            (typeof(ComponentType), "SetIncomplete"),
            (typeof(ComponentType), "ReplacePlaceholders"),
            (typeof(ComponentType), "AddComponent"),
            (typeof(Component), "Update"),
            (typeof(Capability), "Update")
        };

        var publicBypasses = bypasses
            .Where(item => item.Item1.GetMethod(
                item.Item2,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null)
            .Select(item => $"{item.Item1.Name}.{item.Item2}")
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), publicBypasses,
            "Entity mutation must go through the aggregate or an intended entity operation.");
    }

    [TestMethod]
    public void ApplicationUsesBoundaryFoldersAndSharedAtItsRoot()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var topLevel = Directory.GetDirectories(applicationRoot)
            .Select(Path.GetFileName)
            .Where(name => name is not ("bin" or "obj"))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.Contains(topLevel, "Shared");
        Assert.IsFalse(
            topLevel.Contains("UseCases", StringComparer.Ordinal),
            "Application must expose boundaries at its root, not a shared UseCases folder.");

        foreach (var boundary in topLevel.Where(name => name != "Shared"))
        {
            var root = Path.Combine(applicationRoot, boundary!);
            var subdirectories = Directory.GetDirectories(root)
                .Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            CollectionAssert.IsSubsetOf(
                subdirectories, new[] { "Contracts", "Ports", "Usecases" },
                $"{boundary} may contain only Contracts, Ports, and Usecases.");
        }

        var shared = Directory.GetDirectories(Path.Combine(applicationRoot, "Shared"))
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        CollectionAssert.AreEquivalent(
            new[] { "Contracts", "Ports", "Usecases" }, shared,
            "Shared may contain only outbound ports, their shared payloads, and cross-boundary use cases.");
    }

    [TestMethod]
    public void ApplicationBoundariesFollowTheProductStages()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var topLevel = Directory.GetDirectories(applicationRoot)
            .Select(Path.GetFileName)
            .Where(name => name is not ("bin" or "obj"))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEquivalent(
            new[]
            {
                "SoftwareArchitecture",
                "ReadModel",
                "Development",
                "Shared",
                "SystemDesign",
                "Workspace"
            },
            topLevel,
            "Application boundaries follow the product stages plus the read model and Shared.");
    }

    [TestMethod]
    public void BoundariesExposeUseCasesInTheirUsecasesFolder()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var boundaries = Directory.GetDirectories(applicationRoot)
            .Where(path => Path.GetFileName(path) is not ("Shared" or "bin" or "obj"))
            .ToArray();
        Assert.IsTrue(boundaries.Length > 0);

        foreach (var boundary in boundaries)
        {
            var useCases = Path.Combine(boundary, "Usecases");
            if (!Directory.Exists(useCases))
            {
                continue;
            }

            Assert.IsTrue(
                Directory.GetFiles(useCases, "*.cs").Length > 0,
                $"{Path.GetFileName(boundary)} must keep use cases flat in its Usecases folder.");
        }
    }

    [TestMethod]
    public void ContractFilesLiveOnlyInSharedContracts()
    {
        var applicationRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Application");
        var misplaced = Directory.GetFiles(applicationRoot, "*Contracts.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(path => !path.Contains(
                $"{Path.DirectorySeparatorChar}Shared{Path.DirectorySeparatorChar}Contracts{Path.DirectorySeparatorChar}"))
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), misplaced,
            "Use-case contracts are inline; shared contracts are named after their type under Contracts/.");
    }

    [TestMethod]
    public void ComponentTypeTemplatesAreValidScriban()
    {
        var backendSpecs = Path.Combine(
            FindRepositoryRoot(), "src", ".codewise", "specifications", "backend");
        var templates = Directory.GetFiles(backendSpecs, "template.scriban", SearchOption.AllDirectories);
        Assert.IsTrue(templates.Length > 0);

        foreach (var templatePath in templates)
        {
            var errors = new ScribanTemplateValidator().Validate(File.ReadAllText(templatePath));
            Assert.AreEqual(
                0, errors.Count,
                $"{Path.GetRelativePath(backendSpecs, templatePath)}: {string.Join("; ", errors)}");
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Codewise.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate the repository root from the test output directory.");
    }

    [TestMethod]
    public void PlaceholderValueMeaningRulesStayInTheDomain()
    {
        var infraRoot = Path.Combine(FindRepositoryRoot(), "src", "Codewise.Infrastructure");
        var offenders = Directory.GetFiles(infraRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .SelectMany(path => File.ReadLines(path)
                .Select((line, index) => (path, index, line)))
            .Where(entry => entry.line.Contains("a value is required", StringComparison.Ordinal)
                || Regex.IsMatch(
                    entry.line,
                    @"expected a (number|boolean|string|object|keyed array)",
                    RegexOptions.IgnoreCase))
            .Select(entry => $"{Path.GetRelativePath(infraRoot, entry.path)}:{entry.index + 1}")
            .OrderBy(entry => entry, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(), offenders,
            "Placeholder meaning rules (type coercion and emptiness) belong to the domain services, not to storage adapters.");
    }

    private static bool IsMutableCollection(Type type)
    {
        if (!type.IsGenericType)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();
        return definition == typeof(List<>)
            || definition == typeof(IList<>)
            || definition == typeof(ICollection<>);
    }

    private static void AssertNoTechnologyReferences(System.Reflection.Assembly assembly)
    {
        var forbidden = ReferencedAssemblyNames(assembly)
            .Where(name => name.StartsWith("NMF", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("Scriban", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("YamlDotNet", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        CollectionAssert.AreEqual(Array.Empty<string>(), forbidden, $"{assembly.GetName().Name} references infrastructure technologies.");
    }

    private static HashSet<string> ReferencedAssemblyNames(System.Reflection.Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name!).ToHashSet(StringComparer.Ordinal);
}


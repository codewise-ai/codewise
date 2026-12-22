using Codewise.Application.ReadModel.Contracts;
using Codewise.Application.ReadModel.Usecases;
using HotChocolate.Execution.Configuration;
using HotChocolate.Language;
using HotChocolate.Resolvers;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.ReadModel.Contracts;

/// <summary>
/// HotChocolate schema of the architecture read model. Field names mirror the metamodel:
/// scalar attributes return values, references return objects or lists, and every identified
/// item exposes the model key. List references accept an optional id argument that filters
/// the returned items. The schema is read-only; writes go through the REST endpoints and the
/// MCP mutation tools.
/// </summary>
public static class ModelQuerySchema
{    private static readonly IReadOnlyList<Node> Nodes =
    [
        new("Module",
            [
                Text("id", (ArchitectureModule item) => item.Id),
                Text("name", (ArchitectureModule item) => item.Name),
                Text("architectureId", (ArchitectureModule item) => item.ArchitectureId),
                Text("rootPath", (ArchitectureModule item) => item.RootPath)
            ],
            [
                Many("boundaries", "BoundaryBinding", (ArchitectureModule item) => item.Boundaries),
                Many("layers", "Layer", (ArchitectureModule item) => item.Layers),
                Many("capabilityTypes", "CapabilityType", (ArchitectureModule item) => item.CapabilityTypes)
            ]),
        new("Architecture",
            [
                Text("id", (ArchitectureDefinition item) => item.Id),
                Text("name", (ArchitectureDefinition item) => item.Name)
            ],
            [
                Many("layers", "Layer", (ArchitectureDefinition item) => item.Layers),
                Many("capabilityTypes", "CapabilityType", (ArchitectureDefinition item) => item.CapabilityTypes)
            ]),
        new("Layer",
            [
                Text("id", (ArchitectureLayer item) => item.Id),
                Text("name", (ArchitectureLayer item) => item.Name),
                Text("kind", (ArchitectureLayer item) => item.Kind)
            ],
            [
                Many("dependencies", "Layer", (ArchitectureLayer item) => item.Dependencies),
                Many("componentTypes", "ComponentType", (ArchitectureLayer item) => item.ComponentTypes)
            ]),
        new("ComponentType",
            [
                Text("id", (ArchitectureComponentType item) => item.Id),
                Text("name", (ArchitectureComponentType item) => item.Name),
                Text("kind", (ArchitectureComponentType item) => item.Kind),
                Text("filePathTemplate", (ArchitectureComponentType item) => item.FilePathTemplate),
                Flag("isIncomplete", (ArchitectureComponentType item) => item.IsIncomplete),
                Flag("requiresTemplate", (ArchitectureComponentType item) => item.RequiresTemplate),
                Text("cardinality", (ArchitectureComponentType item) => item.Cardinality)
            ],
            [
                Single("baseComponentType", "ComponentType", (ArchitectureComponentType item) => item.BaseComponentType),
                Many("placeholders", "Placeholder", (ArchitectureComponentType item) => item.Placeholders),
                Many("components", "Component", (ArchitectureComponentType item) => item.Components)
            ]),
        new("Placeholder",
            [
                Text("id", (ArchitecturePlaceholder item) => item.Id),
                Text("name", (ArchitecturePlaceholder item) => item.Name),
                Text("valueType", (ArchitecturePlaceholder item) => item.ValueType),
                Flag("many", (ArchitecturePlaceholder item) => item.Many)
            ],
            [
                Many("fields", "PlaceholderField", (ArchitecturePlaceholder item) => item.Fields)
            ]),
        new("PlaceholderField",
            [
                Text("id", (ArchitecturePlaceholderField item) => item.Id),
                Text("name", (ArchitecturePlaceholderField item) => item.Name),
                Text("valueType", (ArchitecturePlaceholderField item) => item.ValueType),
                Flag("required", (ArchitecturePlaceholderField item) => item.Required),
                Flag("many", (ArchitecturePlaceholderField item) => item.Many)
            ],
            [
                Many("fields", "PlaceholderField", (ArchitecturePlaceholderField item) => item.Fields)
            ]),
        new("Component",
            [
                Text("id", (ArchitectureComponent item) => item.Id),
                Text("name", (ArchitectureComponent item) => item.Name)
            ],
            [
                Single("sourceFile", "SourceFile", (ArchitectureComponent item) => item.SourceFile),
                Single("boundaryBinding", "BoundaryBinding", (ArchitectureComponent item) => item.BoundaryBinding),
                Single("boundary", "Boundary", (ArchitectureComponent item) => item.Boundary),
                Many("placeholderValues", "PlaceholderValue", (ArchitectureComponent item) => item.PlaceholderValues)
            ]),
        new("SourceFile",
            [
                Text("path", (ArchitectureSourceFile item) => item.Path),
                Text("sha256", (ArchitectureSourceFile item) => item.Sha256)
            ],
            []),
        new("PlaceholderValue",
            [
                Text("id", (ArchitecturePlaceholderValue item) => item.Id),
                Text("sha256", (ArchitecturePlaceholderValue item) => item.Sha256)
            ],
            []),
        new("Boundary",
            [
                Text("id", (ArchitectureBoundary item) => item.Id),
                Text("name", (ArchitectureBoundary item) => item.Name),
                Text("parentBoundaryId", (ArchitectureBoundary item) => item.ParentBoundaryId)
            ],
            [
                Many("dependencies", "Boundary", (ArchitectureBoundary item) => item.Dependencies)
            ]),
        new("BoundaryBinding",
            [
                Text("id", (ArchitectureBoundaryBinding item) => item.Id),
                Text("name", (ArchitectureBoundaryBinding item) => item.Name),
                Text("targetBoundaryId", (ArchitectureBoundaryBinding item) => item.TargetBoundaryId)
            ],
            [
                Single("target", "Boundary", (ArchitectureBoundaryBinding item) => item.Target)
            ]),
        new("CapabilityType",
            [
                Text("id", (ArchitectureCapabilityType item) => item.Id),
                Text("name", (ArchitectureCapabilityType item) => item.Name),
                Text("cardinality", (ArchitectureCapabilityType item) => item.Cardinality)
            ],
            [
                Many("slots", "CapabilitySlot", (ArchitectureCapabilityType item) => item.Slots),
                Many("capabilities", "Capability", (ArchitectureCapabilityType item) => item.Capabilities)
            ]),
        new("CapabilitySlot",
            [
                Text("id", (ArchitectureCapabilitySlot item) => item.Id),
                Flag("optional", (ArchitectureCapabilitySlot item) => item.Optional)
            ],
            [
                Single("componentType", "ComponentType", (ArchitectureCapabilitySlot item) => item.ComponentType),
                Many("placeholderValues", "CapabilitySlotPlaceholderValue", (ArchitectureCapabilitySlot item) => item.PlaceholderValues)
            ]),
        new("CapabilitySlotPlaceholderValue",
            [
                Text("id", (ArchitectureCapabilitySlotPlaceholderValue item) => item.Id),
                Text("content", (ArchitectureCapabilitySlotPlaceholderValue item) => item.Content)
            ],
            []),
        new("Capability",
            [
                Text("id", (ArchitectureCapability item) => item.Id),
                Text("name", (ArchitectureCapability item) => item.Name)
            ],
            [
                Many("components", "CapabilityComponent", (ArchitectureCapability item) => item.Components)
            ]),
        new("CapabilityComponent",
            [
                Text("slotId", (ArchitectureCapabilityComponent item) => item.SlotId),
                Text("componentId", (ArchitectureCapabilityComponent item) => item.ComponentId),
                Text("layerId", (ArchitectureCapabilityComponent item) => item.LayerId),
                Text("boundaryId", (ArchitectureCapabilityComponent item) => item.BoundaryId)
            ],
            [
                Single("component", "Component", (ArchitectureCapabilityComponent item) => item.Component),
                Single("slot", "CapabilitySlot", (ArchitectureCapabilityComponent item) => item.Slot),
                Single("layer", "Layer", (ArchitectureCapabilityComponent item) => item.Layer),
                Single("boundaryBinding", "BoundaryBinding", (ArchitectureCapabilityComponent item) => item.BoundaryBinding),
                Single("boundary", "Boundary", (ArchitectureCapabilityComponent item) => item.Boundary)
            ])
    ];

    public static IRequestExecutorBuilder AddArchitectureModelQuery(this IRequestExecutorBuilder builder)
    {
        builder.AddQueryType(descriptor =>
        {
            descriptor.Name("Query");
            ConfigureRootField(
                descriptor, "modules", "Module",
                id => new ArchitectureReadModelRequest([id]),
                root => root.Modules);
            ConfigureRootField(
                descriptor, "boundaries", "Boundary",
                id => new ArchitectureReadModelRequest([], [id]),
                root => root.Boundaries);
            ConfigureRootField(
                descriptor, "architectures", "Architecture",
                id => new ArchitectureReadModelRequest([], null, [id]),
                root => root.Architectures);
        });

        foreach (var node in Nodes)
        {
            builder.AddObjectType(descriptor => ConfigureNode(descriptor, node));
        }

        // The fixed architecture read projection walks modules, layers, component
        // types and capability clusters in one query; give it enough field budget.
        builder.ModifyCostOptions(options => options.MaxFieldCost = 5000);

        return builder;
    }

    private static void ConfigureRootField(
        IObjectTypeDescriptor descriptor,
        string name,
        string itemType,
        Func<string?, ArchitectureReadModelRequest> requestFactory,
        Func<ArchitectureRoot, IReadOnlyList<ArchitectureModelItem>> selector)
    {
        descriptor.Field(name)
            .Type(Utf8GraphQLParser.Syntax.ParseTypeReference($"[{itemType}]"))
            .Argument("id", argument => argument.Type(typeof(string)))
            .Resolve(context =>
            {
                var id = context.ArgumentValue<string?>("id");
                var model = context.Service<GetArchitectureModel>();
                return new ValueTask<object?>(selector(model.Execute(requestFactory(id))));
            });
    }

    private static void ConfigureNode(IObjectTypeDescriptor descriptor, Node node)
    {
        descriptor.Name(node.Metaclass);
        descriptor.Description($"An item of the Codewise architecture metamodel ({node.Metaclass}).");
        descriptor.Field("key")
            .Type(typeof(string))
            .Resolve(context =>
            {
                var item = context.Parent<ArchitectureModelItem>();
                return new ValueTask<object?>(item.Id is null ? null : item.Key);
            });

        foreach (var attribute in node.Attributes)
        {
            descriptor.Field(attribute.Name)
                .Type(attribute.ScalarType)
                .Resolve(context => new ValueTask<object?>(attribute.Read(context.Parent<ArchitectureModelItem>())));
        }

        foreach (var reference in node.References)
        {
            var field = descriptor.Field(reference.Name)
                .Type(reference.Type);
            if (reference.IsList)
            {
                field.Argument("id", argument => argument.Type(typeof(string)));
            }

            field.Resolve(context =>
            {
                var value = reference.Read(context.Parent<ArchitectureModelItem>());
                if (!reference.IsList)
                {
                    return new ValueTask<object?>(value);
                }

                var id = context.ArgumentValue<string?>("id");
                return new ValueTask<object?>(Filter(
                    (IReadOnlyList<ArchitectureModelItem>?)value ?? [],
                    id));
            });
        }
    }

    private static IReadOnlyList<ArchitectureModelItem> Filter(
        IReadOnlyList<ArchitectureModelItem> items,
        string? id) =>
        id is null ? items : items.Where(item => item.Id == id).ToArray();

    private static AttributeField Text<TItem>(string name, Func<TItem, object?> read)
        where TItem : ArchitectureModelItem =>
        new(name, typeof(string), item => read((TItem)item));

    private static AttributeField Flag<TItem>(string name, Func<TItem, bool> read)
        where TItem : ArchitectureModelItem =>
        new(name, typeof(bool), item => read((TItem)item));

    private static ReferenceField Many<TItem>(
        string name,
        string itemType,
        Func<TItem, IReadOnlyList<ArchitectureModelItem>> read)
        where TItem : ArchitectureModelItem =>
        new(
            name,
            Utf8GraphQLParser.Syntax.ParseTypeReference($"[{itemType}]"),
            true,
            item => read((TItem)item));

    private static ReferenceField Single<TItem>(
        string name,
        string itemType,
        Func<TItem, ArchitectureModelItem?> read)
        where TItem : ArchitectureModelItem =>
        new(
            name,
            Utf8GraphQLParser.Syntax.ParseTypeReference(itemType),
            false,
            item => read((TItem)item));

    private sealed record Node(string Metaclass, AttributeField[] Attributes, ReferenceField[] References);

    private sealed record AttributeField(
        string Name,
        Type ScalarType,
        Func<ArchitectureModelItem, object?> Read);

    private sealed record ReferenceField(
        string Name,
        ITypeNode Type,
        bool IsList,
        Func<ArchitectureModelItem, object?> Read);
}

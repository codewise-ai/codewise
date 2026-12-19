<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/domain-enums -->
# Domain enums (generic component type)

Generates the enum and companion helper class under each model boundary's `Enums` folder.
Component ids use the kebab-case file stem, so they stay unique within the
module even when the entity type already uses the bare domain name.

## Path template

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/Enums/{{ cw.pascal_case (cw.remove_suffix componentId "-kind") }}Kind.cs
```

For example, `layer-kind` renders `LayerKind.cs`, and `boundary-kind` renders
`BoundaryKind.cs`. The literal `Kind.cs` suffix keeps this type's coverage glob
(`*Kind.cs`) more specific than the entity type's `*.cs` glob.

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | XML documentation block before the enum; empty when none. |
| `namespace` | `text` | Target namespace. |
| `values` | `record`, many | Enum values in declaration order. |

Each `values` item declares:

| Field | Meaning |
|---|---|
| `name` | Enum member name, for example `Regular`. |
| `const` | Helper constant name, for example `RegularValue`. |
| `wire` | Wire value used by `Parse` and `ToWire`, for example `regular`. |
| `display` | Display text used by `ToDisplay`, for example `Regular`. |

The template derives the enum name (`LayerKind`), helper name (`LayerKinds`),
and messages (`Layer kind`, `Unknown layer kind.`) from the component id after
removing the `-kind` suffix. The first value is the default for the `null`/empty
parse case.

## Components

| Component id | File |
|---|---|
| `layer-kind` | `LayerKind.cs` |
| `boundary-kind` | `BoundaryKind.cs` |

These are enums, not entities, so they deliberately live in a separate type from
`domain-entities`. Their ids are unique in the module; the bare `layer` and
`boundary` ids belong to the entity type.

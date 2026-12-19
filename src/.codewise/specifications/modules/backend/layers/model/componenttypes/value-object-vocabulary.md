<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/value-object-vocabulary -->
# Value object vocabulary (semantic component type)

A closed vocabulary enum and its parse/wire helper. The value set is the
semantic placeholder; parse aliases and wire formatting are generated.

## Path template

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/Enums/{{ cw.pascal_case (cw.remove_suffix componentId "-kind") }}Kind.cs
```

`placeholder-value-kind` renders `PlaceholderValueKind.cs`. The literal
`Kind.cs` suffix keeps the vocabulary glob more specific than the value-object
records glob.

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Enum documentation. |
| `helper_summary` | `text` | Helper class documentation. |
| `namespace` | `text` | Target namespace. |
| `values` | `record`, many | Vocabulary values. |

Each `values` item declares:

| Field | Meaning |
|---|---|
| `name` | Enum member name. |
| `wire` | Canonical wire value. |
| `aliases` | Accepted parse aliases. |
| `is_default` | Marks the default value and the `null`/empty parse case. |

## Component

| Component id | File |
|---|---|
| `placeholder-value-kind` | `PlaceholderValueKind.cs` |

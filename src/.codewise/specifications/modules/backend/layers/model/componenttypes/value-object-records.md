<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/value-object-records -->
# Value object records (semantic component type)

Positional immutable records whose value is fully expressed by their components.
The template generates the record header and places named behaviors in the
body.

## Path template

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/ValueObjects/{{ cw.pascal_case componentId }}.cs
```

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Class documentation. |
| `namespace` | `text` | Target namespace. |
| `construction` | `record` | `parameters` of the positional record. |
| `behaviors` | `record`, many | Named operations, queries, and rules. |

## Components

| Component id | File |
|---|---|
| `capability-slot` | `CapabilitySlot.cs` |
| `capability-reference` | `CapabilityReference.cs` |
| `placeholder-value` | `PlaceholderValue.cs` |
| `placeholder-shape` | `PlaceholderShape.cs` |

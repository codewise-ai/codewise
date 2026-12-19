<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/aggregate -->
# Aggregate root (semantic component type)

Generates a domain aggregate root from semantic units. Private fields,
read-only collection views, guards, and other implementation details are
produced by the template.

## Path template

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/Aggregates/{{ cw.pascal_case componentId }}.cs
```

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Class documentation; empty when none. |
| `namespace` | `text` | Target namespace. |
| `role` | `text` | `base` or `entity`. |
| `base` | `text` | Base type; empty when none. |
| `construction` | `record` | `parameters` and `base_arguments` for creation. |
| `attributes` | `record`, many | Semantic identity/state/relation attributes. |
| `parts` | `record`, many | Owned or referenced collections. |
| `behaviors` | `record`, many | Named operations, queries, and rules. |

The item shape matches `domain-entities`; see
[`domain-entities.md`](domain-entities.md) for field-level details.

## Component

`Architecture` renders `Codewise.Model/ArchitectureModel/Aggregates/Architecture.cs` exactly.

- parts: modules, features;
- queries: find module/component/capability, effective views;
- operations: add/update layers, boundaries, component types, components,
  capabilities, features;
- rules: module/component/boundary/capability validation and cycle checks.

<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/domain-entities -->
# Domain entities (semantic component type)

Generates the C# entity classes under each model boundary's `Entities` folder from **semantic
domain units**, not from target-language member shapes. Private fields,
read-only collection views, accessors, guards, and other implementation details
are produced by the template.

## Component id convention

Component ids are Codewise identifiers, not file names. Use kebab-case:

```text
domain-entity
module
component-type
```

The path template converts the id to the target C# name:

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/Entities/{{ cw.pascal_case componentId }}.cs
```

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Class documentation; empty when none. |
| `namespace` | `text` | Target namespace. |
| `role` | `text` | `base` (abstract base) or `entity` (concrete entity). |
| `base` | `text` | Base type; empty for the base entity. |
| `construction` | `record` | How the entity is created. |
| `attributes` | `record`, many | Semantic scalar state, identity, and relations. |
| `parts` | `record`, many | Owned or referenced collections. |
| `behaviors` | `record`, many | Named domain operations, queries, and rules. |

### `construction`

| Field | Meaning |
|---|---|
| `parameters` | Primary constructor parameter list. |
| `base_arguments` | Arguments passed to the base constructor; empty when none. |

### `attributes`

| Field | Meaning |
|---|---|
| `kind` | `identity`, `state`, or `relation`. |
| `name` | Attribute name, for example `Kind`. |
| `type` | Target type, for example `LayerKind` or `SourceFile?`. |
| `setter` | Optional setter, for example `private set`. |
| `initializer` | Optional initializer expression. |
| `description` | Optional domain meaning. |

### `parts`

| Field | Meaning |
|---|---|
| `kind` | `owned` or `relation`. |
| `name` | Semantic plural, for example `layers`. |
| `element_type` | Element type, for example `Layer`. |
| `initializer` | Collection initializer, for example `[]` or `capabilities`. |
| `description` | Optional domain meaning. |

The template derives `_layers` and `Layers` (or `_capabilityTypes` and
`CapabilityTypes`) from `name`.

### `behaviors`

| Field | Meaning |
|---|---|
| `kind` | `operation`, `query`, or `rule`. |
| `name` | Domain operation name, for example `FindLayer` or `AddLayer`. |
| `description` | Optional domain meaning. |
| `text` | Exact implementation block for this named semantic unit. |

`behaviors` replaces the old `members` code blob. Each item is a named domain
unit; private helpers are classified as `rule` or `query`, not as anonymous
members.

## Components

| Component id | File |
|---|---|
| `domain-entity` | `DomainEntity.cs` |
| `module` | `Module.cs` |
| `layer` | `Layer.cs` |
| `boundary` | `Boundary.cs` |
| `component-type` | `ComponentType.cs` |
| `component` | `Component.cs` |
| `capability-type` | `CapabilityType.cs` |
| `capability` | `Capability.cs` |
| `feature` | `Feature.cs` |

All nine components render their source files exactly. `Architecture` remains
under the existing `aggregate` type.

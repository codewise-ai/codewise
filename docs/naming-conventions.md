# Codewise naming conventions

> Part of the canonical guide [`component-construction.md`](component-construction.md).

## Component identifiers

A Codewise **component id** is a model identifier, not a file name. It uses
**kebab-case**:

```text
lowercase-words-separated-by-hyphens
```

Examples:

```text
domain-entity
component-type
capability-type
mcp-server-host
```

The id is stable across the model. It is used by model keys, capability
references, detail links, and the source-file lookup key. It must not be
derived from the target language's file naming.

Existing components whose ids use another style remain valid. New component ids
should use kebab-case.

## File and type naming

The target file name and the generated type name are decided by the component
type's `filePathTemplate` and content template, not by the component id. Use the
template helpers to convert the id:

| Helper | `domain-entity` | `ComponentType` |
|---|---|---|
| `cw.pascal_case` | `DomainEntity` | `ComponentType` |
| `cw.camel_case` | `domainEntity` | `componentType` |
| `cw.snake_case` | `domain_entity` | `component_type` |
| `cw.kebab_case` | `domain-entity` | `component-type` |

`cw.remove_suffix` removes an exact suffix before another conversion, which is
useful when the component id carries a type qualifier:

```scriban
Codewise.Model/Entities/{{ cw.pascal_case (cw.remove_suffix componentId "-kind") }}Kind.cs
```

`layer-kind` becomes `LayerKind.cs`. The component id remains unique in the
module while the path template keeps the `Kind.cs` suffix that coverage uses.

Example path template:

```scriban
Codewise.Model/Entities/{{ cw.pascal_case componentId }}.cs
```

Example content template header:

```scriban
{{ placeholders["modifiers"] }} class {{ cw.pascal_case componentId }}
```

This keeps component ids independent from C#, TypeScript, Python, or any other
target naming convention. Change the path template, not the model id, when the
target convention changes.

The helpers also understand separators (`-`, `_`, whitespace) and camel-case
boundaries, so any source naming style converts to the target convention.


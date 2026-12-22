# Component construction principles

This is the canonical entry point for deciding **when and how** to create a
`ComponentType` and its `Component` instances.

Related references:

- [`naming-conventions.md`](naming-conventions.md) — component ids and path
  template conversion;
- [`semantic-placeholders.md`](semantic-placeholders.md) — what a placeholder
  may and may not represent.

## 1. The two concepts

A **ComponentType** is a *kind*: a stable contract for a role in the system.
It declares:

- a kebab-case `id`;
- a human-readable `name`;
- a `kind` (`concrete` or `abstract`);
- an effective `filePathTemplate`;
- an effective content template (`template.scriban`) when `requiresTemplate` is
  true; the flag defaults to false and lets an agent author the source freely;
- declared placeholders;
- an optional `baseComponentType`.

A **Component** is an *instance* of a kind. It declares:

- a kebab-case `id`, unique inside its module;
- a `name`;
- exactly one boundary from the product boundary catalog;
- exactly one source file that already exists;
- one value for every effective placeholder.

The type is the contract; the component is the concrete source file.

## 2. When a new ComponentType is justified

Create a new type when all of these are true:

1. There is a **domain or architectural role** with a name, not just a folder or
   an arbitrary code shape.
2. Multiple components can follow the same contract, or the contract is a
   deliberate stable kind even if it currently has one instance.
3. The role has its own `filePathTemplate`.
4. The role has its own semantic placeholders and a content template that
   generates the role's source.
5. The role is stable enough to sit in the *kind* band. A volatile
   implementation detail must not force a kind change.

Do **not** create a new type for:

- a utility class or static helper with no domain role;
- a private helper or a method extracted from another component;
- a single file whose only “kind” is its file name;
- a file that differs from an existing type only in data, not in contract;
- a “misc” bucket such as “Common” or “Helpers”.

When two concepts differ only in data, they are components of the same type.

## 3. Reuse and inheritance

Prefer an existing type when the role, path template, and placeholder contract
already fit. Adding a component to an existing type is cheaper and keeps the
model stable.

Use `baseComponentType` when a role is a genuine specialization:

- placeholders and templates are inherited;
- a derived type may add placeholders;
- a derived type may override the path or content template;
- the type hierarchy must stay acyclic.

Do not create an inheritance chain merely to avoid repeating one placeholder.

## 4. Naming and paths

- Component and component-type ids use **kebab-case**.
- The id is a Codewise identifier, not a file name.
- The path template decides the target naming convention:

```scriban
Codewise.Model/Entities/{{ cw.pascal_case componentId }}.cs
```

- Available conversion helpers: `cw.pascal_case`, `cw.camel_case`,
  `cw.snake_case`, `cw.kebab_case`, and `cw.remove_suffix` for qualified ids.
- New ids use kebab-case.
- Prefer one semantic source type per file. If a file contains several unrelated
  types, split them before modeling it as a component.

## 5. Placeholders represent semantics

A placeholder is a **semantic unit**, not a target-language member. Use units
such as:

- `identity`, `state`, `relation`;
- `part` (owned or referenced collection);
- `construction`;
- `rule`, `operation`, `query`.

Do not create placeholders for private fields, read-only views, accessors, or
private helpers. The template generates those from the semantic units.

A placeholder value is required for every effective placeholder. Optional
details may be empty values or optional record fields; undeclared values are
rejected. Placeholder values are persisted as one JSON document beside the
component's model-item specification. Multiline `file` fields keep their content
in a conventional `file/` sidecar; a record may not contain another record.

## 6. The content template is the optional code generator

When `requiresTemplate` is true, the content template owns code structure. It
must:

- produce the exact source file for the component;
- use only declared placeholders and built-in context values
  (`moduleId`, `moduleName`, `moduleRoot`, `layerId`, `layerName`, `componentTypeId`,
  `componentTypeName`, `componentId`, `componentName`);
- remain valid Scriban;
- not rely on undeclared inputs.

When `requiresTemplate` is false, the agent writes the content itself. The path
template still decides the file path, and placeholder values are still stored.

`write_component` re-renders the path and compares it with the agent-written
source file; when the type requires a template it also compares the content. A
mismatch is rejected. The source file must exist before registration, and the
recorded SHA-256 is checked for drift.

A component type may also carry an optional `sample.txt` guide. It is plain
text, local to the type (never inherited), never rendered, and has no effect on
completion. Use it to show a concrete example of the source the type produces;
edit it through the component type API/UI, and read it through MCP as part of
the component type asset package.

## 7. Path templates and coverage

A path template becomes a coverage glob by replacing each Scriban expression
with a single-segment wildcard. A more specific literal suffix wins over a
broader pattern, for example:

```text
Codewise.Model/Entities/*.cs          (entities)
Codewise.Model/Entities/*Kind.cs      (enums/vocabularies)
```

Registered components determine the owner of a file. Files expected by a type
but not registered appear as `unregistered`; files no type expects appear as
“outside the model”. The model is not a file inventory: a file may legitimately
remain outside the model when it has no architectural role.

## 8. Construction checklist

1. **Decide the role** — is this a kind, a component of an existing kind, or
   outside the model?
2. **Define the type** — kebab-case id, name, kind, path template, base type.
3. **Define semantic placeholders** — identity/state/relation/part/construction/
   rule/operation/query.
4. **Write the content template** — generate the exact target source, or set
   `requiresTemplate` to false and let the agent write it.
5. **Create the type** — ensure it has a path template; when
   `requiresTemplate` is true it also needs a non-empty effective template, so
   it is complete.
6. **Define the component** — kebab-case id, boundary, existing source path.
7. **Provide values** — one value per effective placeholder.
8. **Preview and write** — render the path (and content when required), write
   the source, then call `write_component`; content must match exactly only when
   the type requires it.
9. **Verify** — run `verify`, check source/value hashes, coverage, and drift.

## 9. Invariants to keep

- Component ids are unique within a module.
- A component's boundary belongs to the product boundary catalog.
- A source path belongs to exactly one component.
- A component type is complete with a kind and an effective path template, plus
  a non-empty effective content template when `requiresTemplate` is true.
- Effective placeholders and templates flow through the base-type chain.
- Placeholder shapes are valid and nested records are bounded.
- Source and placeholder-value hashes must match the model before the component
  is considered controlled.
- A kind must not be reshaped to accommodate one volatile instance.

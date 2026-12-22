# Architecture design

Use this stage to define the reusable structure: standalone architectures, their layers,
component types, and capability types. Work here before system design and development.
If you do not already know the GraphQL fields, introspect with `query_model` (`__schema` or
`__type`).

## Knowledge

### Architecture, layers, and modules

- An **Architecture** is a standalone structure referenced by modules. It has an `id`, `name`,
  and ordered `layers`.
- A **Layer** has `id`, `name`, `kind` (`regular`, `bottom`, or `top`) and `dependencies` to
  other layers.
  - At most one `bottom` and one `top` layer exist per architecture.
  - Bottom/Top dependencies are contractual and not stored: every layer depends on Bottom,
    Top depends on every layer, and no layer depends on Top.
  - Only `regular` layers declare explicit dependencies, and regular dependencies must stay
    acyclic.
- Modules belong to the system design stage; they reference an architecture by id and reuse
  its layers and component types.

### Component types (kinds)

A **ComponentType** is a contract for a role in the system, not a single file:

- `id`, `name`, `kind` (`concrete` or `abstract`);
- `filePathTemplate` (Scriban) deciding the target path;
- optional `requiresTemplate` (default `false`) and an effective Scriban content template
  (`template.scriban`);
- declared `placeholders`;
- optional `baseComponentType` for specialization;
- `cardinality` (`many`, `one-per-boundary`, `one-per-layer`, `one-per-module`).

Inheritance:

- Effective placeholders and templates flow through the base-type chain.
- A derived type may add placeholders and override path/content templates.
- Replacing a placeholder replaces its whole shape; there is no partial merge.
- The hierarchy must stay acyclic.

A type is **complete** (`isIncomplete: false`) when it has a kind and an effective path
template, plus a non-empty effective content template when `requiresTemplate` is `true`.

Create a new component type only when the role has a domain/architectural name, can be shared
by multiple components (or is a deliberate stable kind), has its own path template and
semantic placeholders. Do **not** create types for utility classes, private helpers, "misc"
buckets, or files that differ from an existing type only in data. Prefer reusing an existing
type; use `baseComponentType` only for genuine specialization.

### Placeholders

A placeholder is a **semantic unit of the domain**, never a target-language member:
`identity`, `state`, `relation`, `part`, `construction`, `rule`, `operation`, `query`.
Do not create placeholders for private fields, accessors, read-only views, or private helpers;
the content template generates those from semantic units.

Shapes:

- `valueType`: `text`, `number`, `boolean`, or `record`;
- `many`: array value/field;
- record placeholders declare nested `fields` with `id`, `name`, `valueType`, `required`, `many`,
  and nested `fields`. Records must contain at least one field; non-record placeholders cannot
  have fields; nested depth is bounded.

### Naming and templates

- Component and component-type ids are kebab-case and independent of the target language.
- Path and content templates are Scriban. Built-in context values include `moduleId`,
  `moduleName`, `moduleRoot`, `layerId`, `layerName`, `componentTypeId`, `componentTypeName`,
  `componentId`, `componentName`, and `placeholders`. Path templates are rendered relative to
  the module's `rootPath` (workspace root by default); the module root is a containment
  boundary, so a rendered path cannot escape it.
- Conversion helpers: `cw.pascal_case`, `cw.camel_case`, `cw.snake_case`, `cw.kebab_case`, and
  `cw.remove_suffix` (for qualified ids such as `layer-kind` → `LayerKind.cs`).
- Example path template: `src/{{ cw.pascal_case componentId }}.cs`.
- Example content access: `{{ placeholders["identity"] }}`.
- When `requiresTemplate` is `true`, the content template must produce the exact source file
  using only declared placeholders and built-in context values.

### Capability types and slots

- A **CapabilityType** is a requirement pattern: `id`, `name`, `cardinality` (`many`,
  `one-per-boundary`, `one-per-layer`, `one-per-module`), and `slots`.
- A **Slot** declares `id`, `optional`, the required `componentTypeKey`
  (`architectureId/layerId/componentTypeId`), and optional forced `placeholderValues`.
- Non-optional slots must be filled by a capability in system design; a capability binding a
  component must match the slot's required component type and layer, and must satisfy forced
  placeholder values.
- Capability type and slot specifications are Markdown sidecars read with
  `read_specification(key)` using the model key.

## How to use this stage

1. **Inspect.** Call `query_model` to list existing architectures, layers, component types, and
   capability types. For an individual type, `read_component_type_context` returns effective
   placeholders, `pathTemplate`, `requiresTemplate`, `isIncomplete`, and the effective
   `contentTemplate` (empty content means no template content yet). `get_component_type`
   reports inheritance details; `read_specification(key)` reads a Markdown specification,
   and `read_component_type_content_template`, `read_component_type_path_template`, and
   `read_component_type_sample` read the individual assets.
2. **Plan the contract.** Decide whether you need a new type, an existing type, a base type, or
   no model entry at all. Pick semantic placeholders and decide whether the template generates
   the source (`requiresTemplate: true`) or you will write it freely (`false`).
3. **Apply the structure.** Use `apply_architecture` in one call, first with `dryRun: true`:
   - `architectureId`, `name`;
   - `layers`: `{ id, name, kind?, dependencies? }`;
   - `componentTypes`: `{ layerId, id, name, kind?, filePathTemplate?, contentTemplate?,
     baseComponentTypeKey?, placeholders?, requiresTemplate? }`;
   - `capabilityTypes`: `{ id, name, cardinality?, slots?: [{ id, optional?,
     componentTypeKey?, placeholderValues? }] }`.
   Items are upserted by id; nothing is deleted. Apply layers and component types before
   capability types (the tool orders them). Component types with `requiresTemplate: true` must
   provide `contentTemplate` or inherit one.
4. **Fine-tune individual items.** For component-type cardinality or targeted updates use
   `create_component_type` and `update_component_type`. Templates have their own read/write
   tools with SHA-256 concurrency (omit `expectedSha256` to create; pass the current hash to
   update):
   - `read_component_type_path_template` / `set_component_type_path_template`;
   - `read_component_type_content_template` / `set_component_type_content_template`;
   - `read_component_type_sample` (the optional local sample guide is read-only through MCP).
5. **Write specifications.** Use `read_specification(key)` and `write_specification` with the
   key returned by `query_model`. Omit `expectedSha256` on create.
6. **Validate.** Re-run `query_model` and `read_component_type_context`; check that every type
   used by system design has `isIncomplete: false` and the intended `requiresTemplate`.

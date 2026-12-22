# System design

Use this stage to instantiate the architecture in the workspace: boundaries, modules that
reference an architecture, module boundary bindings, components, and capabilities. The
architecture stage must be complete first because everything here references its layers and
component/capability types.

## Knowledge

### Boundaries

- **Boundaries** are workspace-level ownership areas (for example `ordering`, `billing`).
  They have `id`, `name`, optional `parentBoundaryId`, and `dependencies` to other boundaries.
- The reserved boundaries `shared` and `composition` always exist in the catalog and appear in
  `query_model`.
- Boundary ids are unique across the workspace; dependency cycles are rejected.

### Modules and boundary bindings

- A **Module** has `id`, `name`, `rootPath` (default `"."`, the workspace root), and
  references an `architectureId`. Its layers, component types, and capability types come from
  that architecture. `rootPath` is the workspace-relative folder the module's architecture
  paths start at; component path templates are rendered relative to it, while registered
  `sourcePath`s stay workspace-relative. Changing `rootPath` is rejected while the module has
  components.
- Each module has module-local **boundary bindings** with `id`, `name`, and `targetBoundaryId`
  (a workspace boundary). Every module implicitly binds `shared` and `composition`.
- Components reference the module-local binding id. Workspace boundaries must be bound into
  the module before components can use them.
- Resolution rules:
  - `write_component` takes `boundaryBindingId` — the module-local binding id.
  - `apply_system_design` component entries take `boundaryId` — a workspace boundary id; the
    apply service uses an existing binding that targets it or creates one named after the
    workspace boundary.
  - Dedicated bind/unbind MCP tools are not currently exposed; author bindings through
    `apply_system_design` (`modules[].boundaries`).

### Components

A **Component** is one concrete instance of a component type in a module:

- `id` (kebab-case, unique within the module), `name`;
- one `sourcePath` - workspace-relative path to a **source file that already exists** and whose
  path matches the module root joined with the component type's effective path template;
- one boundary binding (`boundaryBindingId` for `write_component`);
- a value for every effective placeholder, as canonical YAML matching the declared shape.

Components are registered only after the agent has written the source file. A source path
belongs to exactly one component.

### Capabilities

- A **Capability** is an instance of a capability type inside a module. It has `id`, `name`,
  and component contributions, each binding one component to one slot:
  `{ slotId, componentId, layerId, boundaryId }`.
- Each slot may be bound at most once; non-optional slots must be filled.
- The component must have the layer and component type required by the slot, and its
  placeholder values must match any values the slot forces.

## How to use this stage

1. **Inspect.** Call `query_model` for `boundaries`, `modules` (including `boundaries` bindings,
   `layers.componentTypes.components`, and `capabilityTypes.capabilities`), and `architectures`.
   Read specifications with `read_specification(key)` using the keys returned by `query_model`.
2. **Prepare source files.** For every new or changed component, use the development workflow
   (`codewise://docs/development`): inspect the type with `read_component_type_context`, prepare
   placeholder values, call `preview_component` for the exact path (and content when
   `requiresTemplate` is true), write the file with your own tools, then register it.
3. **Apply the system design.** Call `apply_system_design` first with `dryRun: true`:
   - `boundaries`: `{ id, name, parentBoundaryId?, dependencies? }`;
   - `modules`: `{ id, name, architectureId?, rootPath?, boundaries?: [{ id, name, targetBoundaryId }] }`;
   - `components`: `{ moduleId, layerId, componentTypeId, componentId, name, boundaryId,
     sourcePath, placeholderValues? }`;
   - `capabilities`: `{ moduleId, capabilityTypeId, capabilityId, name, components:
     [{ slotId, componentId, layerId, boundaryId }] }`.
   Items are upserted by id in dependency order (boundaries → modules/bindings → components →
   capabilities); nothing is deleted. Every component source file must already exist. If an
   architecture module is not yet linked, apply the architecture first.
4. **Alternatively register pieces one by one.** Use `write_component` for a single component
   and `write_capability` for a single capability. Both create or update (upsert). `write_component`
   re-renders the path and rejects a mismatched path, missing file, missing/undeclared
   placeholder values, or content mismatch when `requiresTemplate` is true.
5. **Write specifications.** Use `write_specification` with the item key returned by
   `query_model`:
   - `read_specification(key)` reads the Markdown sidecar;
   - omit `expectedSha256` to create, pass the current hash to update.
6. **Validate.** Re-read with `query_model`; check that non-optional slots are filled, modules
   reference the expected architecture, components point at the intended boundary binding, and
   source sync is `inSync` (`check_component_source_sync`). Fix path-addressed errors from
   `apply_system_design` and apply again.

Remember: MCP apply tools never delete model items. Removals require the UI or HTTP API.

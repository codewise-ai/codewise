# Codewise guide

Codewise keeps source code aligned with an explicit software architecture and system design.
The MCP server exposes the model and validates changes; **you (the agent) edit the source
files** and use the MCP tools to design, validate, register, and keep them in sync.

Read this guide first, then read the resource for the stage you are working in.

## Stages

1. **Architecture design** — `codewise://docs/architecture-design`
   Defines standalone architectures: layers, component types (contracts, path/content
   templates, placeholders, inheritance), and capability types with slots. Start here when
   defining or changing structure and contracts.
2. **System design** — `codewise://docs/system-design`
   Instantiates the structure in the workspace: boundaries, modules that reference an
   architecture, boundary bindings, components, and capabilities that fill slots.
3. **Development** — `codewise://docs/development`
   Works per component: placeholder values, rendering/preview, writing the source file,
   registering the component, checking source drift, specifications, and workspace recipes.

Apply changes in that order: architecture → system design → development.

## Shared rules

- **Source files are written by you**, using your own file tools in the project root.
  Codewise never writes source files.
- **Source first, registration second.** A component's source file must already exist at the
  planned path before `write_component` or `apply_system_design` registers it.
- **`requiresTemplate`:**
  - `true` — the source file content must exactly match what `preview_component` renders from
    the effective content template and placeholder values.
  - `false` — you author the content freely, but the path must still match the effective
    path template, and placeholder values are still stored.
- **Ids are kebab-case** (`domain-entity`, `mcp-server-host`). A component id is a model
  identifier, not a file name; path templates and the `cw.*` conversion helpers decide target
  naming.
- **Placeholder values are canonical YAML** matching the declared shape (`text`, `number`,
  `boolean`, `record`; `many` for arrays). Provide one value for every effective placeholder;
  undeclared values are rejected. Use a literal block scalar (`|` or `|-`) for multiline text.
- **Discover the model instead of guessing.** `query_model` runs read-only GraphQL and allows
  introspection (`__schema` and `__type`). Root fields: `architectures`, `modules`,
  `boundaries`. Use the `key` field to address specs.
- **Inspect before you write.** `read_*` and `get_*` tools return specifications,
  effective templates, placeholder shapes, and existing values. Specifications are
  Markdown sidecars addressed by model key: read any item's specification with
  `read_specification(key)` (returns `content` and `sha256`; a bad key and an absent
  sidecar fail with distinct tool errors) and write it with `write_specification`
  (omit `expectedSha256` to create; pass the current hash to update).
- **Validate with `dryRun` first.** `apply_architecture` and `apply_system_design` accept
  `dryRun: true` and return the planned actions plus path-addressed errors. Apply tools upsert
  by id; **nothing is deleted** through MCP.
- **Errors are path-addressed** (for example `components[orders/order].sourcePath`). Fix the
  reported location and apply again rather than working around validation.
- **Prefer reuse.** Add a component to an existing type when the contract fits; create a new
  type only for a real, stable domain/architectural role.
- **Reuse checks:** `check_component_source_sync` reports `missing`, `untracked`, `changed`,
  or `inSync` for a component's registered source hash.

## MCP surface at a glance

- Read model: `query_model`.
- Read specifications: `read_specification(key)` for every model item; write them with
  `write_specification`.
- Read other assets: `read_component_type_context`, `read_component_type_content_template`,
  `read_component_type_path_template`, `read_component_type_sample`,
  `read_component_placeholder_values`, `read_placeholder_value`.
- Author architecture: `apply_architecture`, `create_component_type`,
  `update_component_type`, `set_component_type_path_template`,
  `set_component_type_content_template`.
- Author system design: `apply_system_design`, `write_component`, `write_capability`.
- Author development data: `set_placeholder_value`, `write_specification`, recipe tools
  (`list_recipes`, `get_recipe`, `save_recipe`, `check_recipe`, `set_recipe_state`,
  `get_recipe_placeholder_value`, `set_recipe_placeholder_value`).
- Render and validate: `read_component_type_context`, `preview_component`,
  `check_component_source_sync`.
- Boundaries/bindings can be authored through `apply_system_design`
  (`boundaries`, `modules[].boundaries`).

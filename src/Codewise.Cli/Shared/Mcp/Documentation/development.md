# Development

Use this stage to turn the architecture and system design into real, registered source files:
prepare placeholder values, render templates, write source files, register components, and keep
the model and files in sync. You write files with your own tools; Codewise validates and records
them.

## Knowledge

### Placeholder values

- Values are canonical **YAML** matching the declared placeholder shape:
  - `text`: raw string; use a literal block scalar (`|` or `|-`) for multiline text;
  - `text` + `many`: YAML sequence or newline-separated text as accepted by the binder;
  - `number`: numeric value;
  - `boolean`: `true`/`false`;
  - `record`: YAML mapping with declared `fields`; `many` means a sequence.
- Every effective placeholder needs a value; values for undeclared placeholders are rejected;
  optional record fields may be omitted.
- Values are stored as component-owned `.yaml` assets and protected by SHA-256 concurrency:
  omit `expectedSha256` to create, pass the current hash to update. The get tools verify stored
  hashes.
- Placeholder meanings are semantic (`identity`, `state`, `relation`, `part`, `construction`,
  `rule`, `operation`, `query`), not target-language members.

### Source files and templates

- The source file must exist **before** registration, at the project-relative path produced by
  the effective path template.
- When the component type's `requiresTemplate` is `true`, the file content must exactly match
  what `preview_component` renders from the effective content template and placeholder values.
  When `false`, content is free-form; the path and placeholder values are still validated.
- `get_component_type_context` is the quickest way to read a type's current contract:
  `requiresTemplate`, `isIncomplete`, `pathTemplate`, effective placeholders, and effective
  `contentTemplate` (its content is empty when the type has no template content yet).
  Use `get_component_type` for inheritance metadata and `read_component_type_assets` for
  specification, templates, sample, and placeholder specifications together.
- `check_component_source_sync` compares the registered source hash with the file on disk and
  returns `missing`, `untracked`, `changed`, or `inSync`.

### Component assets and capabilities

- `write_component` creates or updates a component (there is no separate create/update tool),
  validates path/content/placeholders, stores placeholder values, and persists the model
  atomically. It never writes the source file.
- `read_component_assets(moduleId, layerId, componentTypeId, componentId)` returns the
  component's Markdown specification and all stored placeholder values in one call.
- `write_capability` creates or updates a capability inside a module's capability type, binding
  components to slots (`slotId`, `componentId`, `layerId`, `boundaryId`). `read_capability_assets`
  reads a capability's specification.
- Specifications are Markdown sidecars addressed by model key; read via
  `codewise://specifications/{key}`, write via `write_specification` with SHA-256 concurrency.

### Recipes (change plans)

- Recipes are workspace-level change plans with `id`, `state` (`pending`, `in-progress`, `done`),
  capabilities/components, and stored placeholder values. A recipe is a plan, never source
  content.
- Tools: `list_recipes`, `get_recipe`, `save_recipe`, `check_recipe` (read-only validation
  against the current model), `set_recipe_state`, `get_recipe_placeholder_value`,
  `set_recipe_placeholder_value`. Read/write the recipe specification at
  `@RECIPES/{recipeId}` through `write_specification`.

## How to use this stage

1. **Read the contract.** Call `query_model` to locate the module, layer, component type, and
   existing component. Call `get_component_type_context` for the type's effective placeholders,
   path template, content template, `requiresTemplate`, and `isIncomplete`. For a deeper look
   call `read_component_type_assets` or `get_component_type_sample` (the sample is plain text,
   never rendered).
2. **Check existing input.** Find stored values with `get_component_placeholder_values` or
   `get_placeholder_value`. For a new component, prepare YAML values for every effective
   placeholder; you may persist them ahead of time with `set_placeholder_value` (one value at a
   time, SHA-256 guarded) or pass them directly to `write_component`.
3. **Preview.** Call `preview_component` with the type identifiers, proposed component id and
   name, the placeholder values, and `boundaryBindingId` when the path template groups by
   boundary. Set `allowExistingFile: true` when updating an existing file. It returns the exact
   path (and rendered content) without writing anything; invalid values are reported with the
   expected shape.
4. **Write the source file.** Use your file tools to create or update the project-relative path
   from the preview. If `requiresTemplate` is `true`, write the rendered content exactly.
5. **Register.** Call `write_component` with `moduleId`, `layerId`, `componentTypeId`,
   `componentId`, `name`, `boundaryBindingId`, `sourcePath`, and `placeholderValues`. It
   validates the existing file, path template, content (when required), and placeholder shapes,
   then persists the model atomically.
6. **Verify.** Call `check_component_source_sync` for the component; `inSync` means the recorded
   hash matches the file. Re-run `write_component` after intentional file edits (or edit via
   preview → write → write_component again). If validation reports drift or mismatch, fix the
   file/values and retry rather than bypassing the check.
7. **Capabilities and specifications.** Author capabilities with `write_capability` (or
   `apply_system_design`), and document components/types/capabilities/recipes with
   `write_specification` using keys returned by `query_model`.
8. **Workspace checks.** The CLI command `codewise verify` validates the persisted workspace
   model; the UI/HTTP API expose coverage (`/api/coverage`) for files expected, registered,
   unregistered, or drifted.

# Codewise Agent Instruction

Codewise defines its concepts and the invariants that hold them together. The method of
reaching a result is delegated to you: choose your own strategy, reuse what helps, split
the work as you see fit.

> **Strategy is delegated; invariants are not.** The invariants exist for one purpose:
> to keep the codebase based on the model. Never work around them.

---

## Concept Tree

The concepts form a tree of containment plus a graph of
cross-references:

```
Architecture
└── Module (id, name)
	├── Layers (ordered)
	│   └── Layer (id, name, kind, dependencies → other Layers)
	│       └── ComponentType (id, name, kind, filePathTemplate)
	│           ├── Placeholder (id, name)          — declared inputs
	│           └── Component (id, name)
	│               ├── SourceFile (path)           — containment, exactly one
	│               └── Boundary (reference)        — exactly one
	├── Boundaries
	│   └── Boundary (id, name, dependencies → other Boundaries)
	└── CapabilityTypes
		└── CapabilityType (id, name)
			├── Slot (id, optional, componentType → ComponentType)
			└── Capability (id, name, component → Component, slot → Slot)
```

## Concept Definition

Concepts form one spectrum from abstract to concrete. Abstraction drives volatility: the
closer a concept is to an instance, the more often it changes and the smaller the blast
radius of a change. Position on the spectrum therefore says both what a concept is and
how stable to treat it.

| Band | Concepts | Volatility | Blast radius |
|---|---|---|---|
| **Kind** (abstract) | ComponentType, CapabilityType | rare | every instance |
| **Structure** | Module, Layer, Boundary | rare | one module |
| **Instance** (concrete) | Component, Capability | frequent: Component < Capability | local |

Change flows down the spectrum: changing a band forces every instance below it to be
revisited. Never reshape a more stable band to accommodate a more volatile one.

**Module** *(structure)* — an independently owned unit of the system; scope for layers,
boundaries, and capability types.
Fields: `id`, `name`. IDs are unique per module.

**Layer** *(structure)* — a horizontal slice inside a module (e.g. `application`, `shared`).
Fields: `id`, `name`, `kind` (`regular`, `bottom`, `top`), `dependencies` → other Layers.
A module may contain at most one `bottom` and one `top` layer. Bottom and Top dependencies
are contractual and are not stored: every layer depends on Bottom, Top depends on every
layer, and no layer depends on Top. Only `regular` layers may declare explicit dependencies,
and the regular dependency graph must stay acyclic.

**Boundary** *(structure)* — a vertical ownership area inside a module.
Fields: `id`, `name`, `kind` (`regular`, `shared`, `root`), `dependencies` → other Boundaries.
A module may contain at most one `shared` and one `root` boundary. Shared and Root
dependencies are contractual and are not stored: every boundary depends on Shared, Root
depends on every boundary, and no boundary depends on Root. Only `regular` boundaries may
declare explicit dependencies, and the regular dependency graph must stay acyclic.

**ComponentType** *(kind)* — a *kind* of component: its path template and declared
placeholders. May inherit from a `baseComponentType`. The type is the contract;
components are instances of it.
Fields: `id`, `name`, `kind`, `filePathTemplate`, `baseComponentType` (optional).

**Placeholder** *(kind)* — a named input a component type requires to render a
component (e.g. `db-connection`).
Fields: `id`, `name`. Every declared placeholder must be given a value when rendering;
values for undeclared placeholders are rejected.

**Component** *(instance)* — a concrete instance of a component type: a real source file
placed in a boundary.
Fields: `id`, `name`, `sourceFile` (path, exactly one), `boundary` (reference, exactly
one). Registered only after its source file exists at the declared path.

**CapabilityType** *(kind)* — a *requirement pattern*: named slots, each demanding a
component of a specific component type.
Fields: `id`, `name`, `slots` → Slot.

**Slot** *(kind)* — one demand inside a capability type.
Fields: `id`, `optional`, `componentType` → ComponentType. Non-optional slots must be
filled for the capability to be satisfied.

**Capability** *(instance)* — a fulfillment of a capability type: binds one component into
each slot.
Fields: `id`, `name`, `component` → Component, `slot` → Slot. Valid only when every
non-optional slot is bound.

### Relations

1. **Containment** — module → layer → componentType → component. Where things live.
2. **Dependency rules** — layer.dependencies, boundary.dependencies. What may reference what.
3. **Composition** — capability → component. What the product needs and what fulfills it.

## Invariants
*	agent can create/update/delete any instance model entity (component, capability) but cannot create/update/delete any kind or structure model entity (componentType, capabilityType, module, layer, boundary).

### Component
*  `component` should be changed/created after the `source file` is created/changed.
*  `render_component` mcp tool get `component type`, `placeholder values`, and `boundary` to render the source file content and path.
	
### Component Type
*  each component type has layer, boundary, module as default placeholders and will automaticaly provide for rendering each component.
*  each component type has a file path template that will be used to create the source file of the component.
*  component ids use kebab-case (`domain-entity`) and are not file names; `filePathTemplate` converts them to the target naming with `cw.pascal_case`, `cw.camel_case`, `cw.snake_case`, or `cw.kebab_case`. Use `cw.remove_suffix` first when the id carries a type qualifier (`layer-kind`).
*  placeholders are semantic domain units (identity, state, relation, part, construction, rule, operation, query), not target-language members; fields, read-only views, getters/setters, and private helpers are generated by the template.
*  the canonical construction rules are in `docs/component-construction.md`; follow them when deciding between a new type, an existing type, or leaving a file outside the model.


### Codewise MCP tools

| Concern | Tools |
|---|---|
| Read the big picture | `get_architecture_map` (modules, layers, boundaries, dependency rules, capability graph, health/drift) |
| Read one entity | `get_entity_context` (entity detail, slot fill state, missing source/spec/template) |
| Draft a change | `draft_*` tools per entity kind — writes a **draft**, never `current` |
| Check a draft | `validate_draft` (placeholders, slots, feature tree, backward compatibility, placement rules) |
| Compare | `diff_draft` (draft vs. current) |
| Apply | `promote(entityId, expectedBasedOn)` / `discard_draft(entityId)` |
| Preview source | `preview_component` (returns content + exact path, writes nothing) |
| Model item specs | List identified model URIs and read/create/update their Markdown sidecars (SHA-256 concurrency) |



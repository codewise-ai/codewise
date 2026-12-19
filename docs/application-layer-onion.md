# Boundary design

Codewise uses two boundary levels:

- **Domain boundaries** are defined by aggregate root. They own entities and
  domain behavior.
- **Application boundaries** are defined by capability. They own use cases,
  contracts, and application ports.

A boundary may reference its own components and any ancestor boundary. It must
not reference sibling or descendant application types. `Shared` is visible to
all boundaries but must not reference them.

## Domain boundaries

```text
ArchitectureModel
BoundaryCatalog
WorkspaceModel

Shared
```

| Boundary | Owns |
|---|---|
| `ArchitectureModel` | `Architecture`, `Module`, `Layer`, `ComponentType`, `Component`, `CapabilityType`, `CapabilitySlot`, `Capability`, and their keys, value objects, enums, and services |
| `BoundaryCatalog` | `BoundaryCatalog` (aggregate), `Boundary`, `BoundaryKey`, `BoundaryIds`, and the workspace-wide boundary dependency graph |
| `WorkspaceModel` | `Workspace`, ignore policy, workspace file classification, and glob/path rules |
| `Shared` | `DomainEntity`, `ParsedScalar`, `IdentifierSegment`, `TemplateMemberName` |

`BoundaryCatalog` is a separate aggregate stored in `boundaries.json`. A boundary
is a workspace-level concept with two reserved members that always exist:
`shared` and `composition`. Users cannot add, rename, remove, or re-parent them;
`shared` is an implicit dependency of every regular boundary and `composition`
depends on every other boundary.

Modules do not place components in workspace boundaries directly. A module owns
`BoundaryBinding` instances: each binding has a module-local id and name plus a
required `TargetBoundaryId`. Components reference the local binding id, so a
module can rename or re-map a workspace boundary without changing the workspace
catalog. A module binds each workspace boundary at most once (no aliases), and
the binding hierarchy is derived from the target boundaries rather than stored.
`ArchitectureModel` may reference `BoundaryCatalog` one way for cross-aggregate
consistency; `BoundaryCatalog` must not reference the other model boundaries.

`WorkspaceModel` is a separate aggregate and references only `Shared`.

Model folders mirror the domain boundaries:

```text
Codewise.Model/
  ArchitectureModel/
    Aggregates/
    Entities/
    Enums/
    ValueObjects/
    Services/
  BoundaryCatalog/
    Aggregates/
    Entities/
    Enums/
    ValueObjects/
  WorkspaceModel/
    Aggregates/
    Enums/
    ValueObjects/
    Services/
  Shared/
    Entities/
    ValueObjects/
```

Model namespaces:

```text
Codewise.Model.ArchitectureModel
Codewise.Model.BoundaryCatalog
Codewise.Model.WorkspaceModel
Codewise.Model.Shared
```

`Shared` files may use neither of the other model boundaries. Domain isolation
is enforced by model namespaces and per-boundary `using` directives.

## Application boundaries

Application boundaries follow the product stages. Each stage owns the use cases
for the concepts it presents:

```text
ArchitectureModel
├── SoftwareArchitecture module, layer, component type, capability type
├── SystemDesign         boundary
└── Development          component, capability

WorkspaceModel
└── Workspace            workspace, ignore policy, coverage, verification

ReadModel                read model (ArchitectureModel)
Shared
Composition
```

These are conceptual levels of one design. In code the boundaries are siblings,
so the "no sibling references" rule stays enforceable; coordination goes
through the aggregate, not through application contracts.

`ReadModel` is the cross-cutting read model. It projects the
architecture model for GraphQL and MCP and owns no write use case.
`Composition` is the outer delivery layer: hosts, transports, and the
dependency-injection root.

## Application layout

```text
Codewise.Application/
  SoftwareArchitecture/
    Usecases/
    Contracts/
  ReadModel/
    Usecases/
    Contracts/
    Ports/
  Development/
    Usecases/
    Contracts/
  SystemDesign/
    Usecases/
    Contracts/
  Workspace/
    Usecases/
    Contracts/
    Ports/
  Shared/
    Usecases/
    Contracts/
    Ports/
```

Namespaces are flat per boundary:

```text
Codewise.Application.<Boundary>.Usecases
Codewise.Application.<Boundary>.Contracts
Codewise.Application.<Boundary>.Ports
```

Rules:

- Use cases are concrete classes with one public `Execute` method. No inbound
  use-case interfaces.
- Operation-specific request and result contracts live in the use-case file.
  Contracts shared by several use cases in one boundary live in that boundary's
  `Contracts` directory, one public type per file.
- Only cross-boundary contracts, outbound ports, and use cases that serve every
  concept live in `Shared`.
- Shared use cases address their subject by stable model identity (the model
  key), not by resource-specific identifiers.
- A boundary's `Ports` directory holds outbound ports owned by that boundary.
  A port consumed by more than one boundary stays in `Shared/Ports`.
- A port whose adapter is a delivery technology (for example the GraphQL query
  executor) may be implemented in the delivery layer instead of Infrastructure.
- There are no `Rules`, `Services`, or `Projections` folders. Technical adapters
  and format rules stay in Infrastructure.

## Naming

- Name application classes for intent (`CreateBoundary`, `GetBoundary`), not
  `Handler`.
- Name boundaries for the stage or responsibility they own, not for a single
  model type.
- Pure translations between contracts and the model use `<Role>Mapper`. Storage
  conventions, path/glob parsing, and format rules belong in Infrastructure
  behind a port.

## Dependency rule

- `Codewise.Model` depends on no project.
- `Codewise.Application` depends on `Codewise.Model` and the base framework only.
- `Codewise.Infrastructure` depends on Application and Model and owns technology.
- `Codewise.Cli` composes the layers and owns delivery.

Boundary nesting does not change project references. Domain isolation is
enforced by model namespaces. Application isolation is enforced by role
namespaces and architecture tests.

## Model

The boundary catalog stores workspace-wide ancestry with `parentBoundaryId` and
the dependency graph. A module's `BoundaryBinding` gives each used boundary a
local id and name. Path templates use the local binding id, so domain and
application files stay flat per module binding:

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/Aggregates/{{ cw.pascal_case componentId }}.cs
Codewise.Application/{{ cw.pascal_case boundaryId }}/Usecases/{{ cw.pascal_case componentId }}.cs
```

A component belongs to exactly one layer and one module boundary binding. The
binding targets one workspace boundary, and the modules that participate in a
workspace boundary are derived from those bindings rather than stored on it.

## Templates

Each component type has its own semantic placeholder layout. Templates own code
structure; placeholders own meaning.

| Component type | Placeholders |
|---|---|
| `command-use-case-contract` | `summary`, `operations` (`name`, `description`, `request`, `result`) |
| `query-use-case-contract` | `summary`, `queries` (`name`, `description`, `criteria`, `result`) |
| `named-query-use-case-contract` | `summary`, `queries` (`name`, `description`, `criteria`, `result`) |
| `use-case-handler` | `summary`, `dependencies`, `operations`, `rules`, `steps` |
| `use-case-contracts` | `requests`, `responses`, `results` (each with `name`, `description`, `fields`) |
| `shared-port` | `summary`, `operations` (`name`, `description`, `request`, `result`) |
| `shared-contract` | `summary`, `values` (`name`, `description`, `fields`) |
| `shared-rule` | `summary`, `rules` (`name`, `description`, `input`, `result`, `text`) |
| `shared-service` | `summary`, `dependencies`, `operations` |
| `shared-projection` | `summary`, `mappings` (`name`, `description`, `source`, `target`, `text`) |
| `domain-services` | `summary`, `operations`, `rules` |
| `domain-vocabulary` | `summary`, `values` (`name`, `wire`, `aliases`, `is_default`, `description`) |
| `format-adapters` | `summary`, `format`, `operations` |

Contract fields are semantic data units: `name`, `type`, and `meaning`.
Behavioral placeholders (`rules`, `steps`, `text`) are named semantic units, not
anonymous blocks of member code.

Components record their source file and placeholder-value hashes; templates and
placeholder values define how each component is constructed.

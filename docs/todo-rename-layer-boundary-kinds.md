# TODO: rename layer kinds

Status: **boundary kinds removed**; layer kinds pending.

`BoundaryKind` is gone: workspace boundaries no longer carry a kind. The
reserved `shared` and `composition` boundaries are identified by their fixed
ids, and every other boundary is an ordinary nesting node. Only the layer-kind
rename below remains.

## Boundary kinds (`BoundaryKind`)

Removed. No kind is stored, parsed, or exposed for boundaries.

## Layer kinds (`LayerKind`)

| Current wire | New wire | Enum member |
| --- | --- | --- |
| `top` | `root` | `LayerKind.Root` |
| `bottom` | `foundation` | `LayerKind.Foundation` |
| `regular` | `regular` | `LayerKind.Regular` (unchanged) |

Note the deliberate cross-rename: **boundary** `root` becomes `shell`, while
**layer** `top` becomes `root`. Do not let the two axes drift.

## Checklist

- [ ] Model enums
  - [ ] `src/Codewise.Model/ArchitectureModel/Enums/LayerKind.cs` — enum members,
        `LayerKinds` wire constants (`top` → `root`, `bottom` → `foundation`),
        `Parse`, `ToWire`, `ToDisplay`, and the error messages that list the
        accepted values.
  - [x] `src/Codewise.Model/BoundaryCatalog/Enums/BoundaryKind.cs` — removed.
  - [ ] Check display strings: `Top` → `Root`, `Bottom` → `Foundation`,
        `Root` → `Shell` (used by exception messages such as
        "already has a {kind} layer" and "cannot depend on Top layer").
- [ ] Aggregates and invariants
  - [ ] `Architecture.cs` — `EffectiveLayerDependencies`, `EnsureLayerKindAvailable`,
        dependency validation, cycle checks; update references and messages.
  - [x] `BoundaryCatalog.cs` and `Boundary.cs` — reserved `shared`/`composition` handling.
  - [x] `Module.cs`, component/boundary-binding compatibility rules.
- [ ] Persistence and migration (decide before implementing)
  - [ ] `ArchitectureModel/Json/Documents/LayerDocument.cs` and
        `BoundaryCatalog/Json/Documents/BoundaryDocument.cs` serialize the wire
        values, so the on-disk model must be migrated.
  - [ ] Decide whether the reader accepts the legacy words (`top`, `bottom`,
        `root` for boundaries) and normalizes them, or whether a one-time
        migration rewrites `architecture.json`, `boundaries.json`,
        `system-design.json`, and `.codewise/architectures/*.json`.
  - [ ] Both workspaces must keep loading: `src/.codewise` and
        `medilog/.codewise`.
- [ ] Application use cases, contracts, and validation messages
  - [ ] `CreateLayer`, `UpdateLayer`, `CreateBoundary`, `UpdateBoundary`.
  - [ ] Any contract/request field that validates the allowed kind strings.
- [ ] CLI authoring and tools
  - [ ] `ApplyArchitectureService`, `ApplySystemDesignService`, and the MCP/HTTP
        request shapes that accept `top`/`bottom`/`root`.
  - [ ] GraphQL projection/exposure of layer kinds.
- [ ] UI (`src/Codewise.Ui`)
  - [ ] `software-architecture/application/model/vms/creation.ts` — the
        `["regular", "bottom", "top"]` allow-lists.
  - [ ] `CreateLayerDialog.tsx`, `EditLayerDialog.tsx` option values and labels.
  - [ ] Layer/boundary detail views, filters, fixtures
        (`fixtures/architecture-design.ts` uses
        `bottom`/`top`/`shared`/`root`).
  - [ ] Any i18n/labels that show `Top`/`Bottom`/`Root`/`Shared`.
- [ ] Tests
  - [ ] `LayerInvariantTests`, `BoundaryInvariantTests`,
        `ComponentWorkflowTests`, `JsonArchitecturePersistenceTests`,
        `ModelGraphQlQueryTests`, `TestArchitecture`, and frontend fixtures.
  - [ ] Add a persistence test proving legacy documents still load (or fail
        loudly if the migration route is chosen).
- [ ] Docs
  - [ ] `docs/component-construction.md`, `docs/semantic-placeholders.md`,
        `docs/frontend-architecture.md`, and `README.md` mentions of
        top/bottom/root/shared.
- [ ] Final verification
  - [ ] `dotnet test tests/Codewise.Application.Tests/Codewise.Application.Tests.csproj`
  - [ ] `dotnet run --project src/Codewise.Cli/Codewise.Cli.csproj -- verify src`
  - [ ] `dotnet run --project src/Codewise.Cli/Codewise.Cli.csproj -- verify medilog`
  - [ ] `npm --prefix src/Codewise.Ui run build`

## Open decisions

- [ ] Legacy-value compatibility vs. one-time data migration (see persistence).
- [ ] Whether `regular` should also be renamed (currently kept as-is).
- [ ] Whether the UI keeps the old labels for one release with a deprecation
      note.

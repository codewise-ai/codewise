# Codewise frontend architecture

Status: **Phase 7 UI (source files, assets, verify dashboard) implemented; model registration pending the workspace owner's rules**. This document is the single source of
truth for the new `src/Codewise.Ui` application. The previous UI implementation is
not retained; only the backend contracts and the Codewise architecture model survive.

Reference implementation: `E:\Projects\LexoriaProject\lexoria\web_app\front-end`.
The reference is used for layering, file roles, dependency direction, state and form
patterns, and the third-party stack. Codewise-specific rules are called out explicitly.

Visual source of truth: [`tmp/ui-proposal/all-pages.html`](../tmp/ui-proposal/all-pages.html).
When the two mockups disagree, `all-pages.html` wins. `index.html` is the earlier
desktop-only proposal. The shell, dashboard, workspace menu, mobile navigation and all
screen compositions follow `all-pages.html`.

---

## 1. Goals

- One vertical slice per product area, with the same internal shape.
- Clear dependency direction: UI never talks to HTTP or persistence directly.
- A single composition root that decides real adapters versus fixtures.
- Third-party UI primitives first (daisyUI, Tailwind, lucide), custom code last.
- Light and dark themes as a first-class product feature.
- Predictable, reviewable phases: each phase ships one complete page family.

Non-goals for phase 1: authentication, authorization, offline mode, mobile app,
component-level code generation from the Codewise model.

---

## 2. Stack and third-party policy

| Concern | Library | Policy |
| --- | --- | --- |
| Runtime | React 19 + TypeScript (strict) | Function components only. No class components. |
| Build | Vite 6 + `@vitejs/plugin-react-swc` | `@/` alias maps to `src/`. |
| Styling | Tailwind CSS 4 + daisyUI 5 | **Use daisyUI first** for behavior and structure. The product token layer overrides size, radius and color to match `all-pages.html`; custom markup is allowed only where the mockup defines a different visual contract (for example the 34px flat primary button). |
| Icons | `lucide-react` | The only icon set. Do not add a second icon package. |
| Routing | `react-router-dom` 6 | Nested routes, layout routes, lazy feature routers. |
| State | `zustand` (vanilla stores) | Stores live in `application`. React `useState` is only for local UI state (open/closed, selected tab). |
| HTTP | `axios` behind `HttpClient` | No direct `axios`/`fetch` outside `shared/infrastructure/http`. |
| Validation | `zod` + `react-hook-form` + `@hookform/resolvers` | Request models (`vms`) are zod schemas; forms use `zodResolver`. |
| Markdown | `react-markdown` | Specification tabs render Markdown read-only; no bespoke parser. |
| Class names | `clsx` + `tailwind-merge` | One `cn()` helper in `shared/presentation/utils`. |

Rules of precedence:

1. A daisyUI component/class combination exists → use it.
2. A repeated composition of daisyUI primitives exists in three or more places → wrap it
   in `shared/presentation/components/ui`.
3. Only then write a new component.
4. No CSS files per component. Theme tokens and global resets live in `src/style.css`;
   everything else is Tailwind utilities on daisyUI components.

---

## 3. Layers and dependency direction

```text
wiring  ──────────────►  presentation
        │                                   │
        ├──────────────► infrastructure     │
        │                     │             │
        └──────────────► application ◄──────┘
                              │
                              ▼
                            common
```

Layers are technical rings that repeat inside every boundary: the boundary decides the
folder, the layer decides the ring.

| Layer | Owns | May depend on | Must not depend on |
| --- | --- | --- | --- |
| `common` | Framework-agnostic primitives: value types, pure helpers, generic paging (types, `paginate()`, paged list store/hook), HTTP client, theme, UI kit, form system | - | `application`, `infrastructure`, `presentation`, `wiring` |
| `application` | Ports (`*-apis.ts`), DTOs, VMs (zod), constants, services, stores, providers | `common`, its own boundary's public barrel | React, HTTP, concrete adapters |
| `infrastructure` | `Http*Apis` and `InMemory*Apis`, endpoint constants, fixtures | its own `application`, `common` | `presentation` |
| `presentation` | Routes, hooks, pages, templates, organisms, molecules | its own `application` (types and store contracts), `common` | its own `service`, concrete adapters |
| `wiring` | Entry points, route table, composition root, config, stylesheets | everything | — |

Cross-feature communication goes through:

- the boundary's `index.ts` barrel, or
- a provider contract in `shared/application/abstractions/provider` (boundary `shared`)
  that the owning boundary implements and `wiring` injects into the consumer.

Never import another boundary's `infrastructure`, `presentation`, or internal files.

---

## 4. Boundaries

### 4.1 Technical boundaries

| Boundary | Responsibility |
| --- | --- |
| `shared` | The reserved shared boundary: `ApplicationError`, paging/sorting types, HTTP client, theme, UI kit, form system, plus the app shell (top bar, workspace menu, mobile nav) and the cross-feature workspace data (port, store, adapters, coverage). Its `common` layer holds only framework-agnostic primitives. |
| `<boundary>` | One product boundary per area: `development`, `software-architecture`, `system-design`, `workspace`. |
| `composition` | The reserved composition boundary: app shell wiring — `main.tsx`, `App.tsx`, `routes.tsx`, `config.ts`, `setupApp`, per-boundary setup modules (layer `wiring`). |

### 4.2 Product boundaries (Codewise IA)

| Boundary | Owns | Pages (planned) |
| --- | --- | --- |
| `workspace` | Workspace directory, model summary, source coverage, verify | Dashboard overview (`/`), workspace page (`/workspace`), source files, assets |
| `software-architecture` | Module, layer, component type, capability type | Module list/detail, layer detail, component type detail, capability type list/detail |
| `system-design` | Boundary | Boundary tree/detail |
| `development` | Component, capability | Component catalog/detail, placeholder values, capability assignment |

These four are the top-level boundary folders and the navigation sections. `shared`
and `composition` are not product areas.

The `system-design` area owns the workspace-level boundary *pages*. The boundary
entity itself lives in the workspace `BoundaryCatalog` aggregate (one
`boundaries.json`), not inside a module; the pages derive each boundary's module
participation from the module bindings that target it.

---

## 5. Directory layout

```text
src/Codewise.Ui/src/
├─ shared/                      # reserved shared boundary — project code every boundary may use
│  ├─ common/                   # layer common (bottom): no React, no domain knowledge
│  │  ├─ model/types/           # error.ts, paging.ts, sorting.ts
│  │  ├─ services/              # paginate.ts (pure filter/slice helper)
│  │  └─ stores/                # paged-list-logic.ts (client-side list store)
│  ├─ application/
│  │  ├─ abstractions/api/      # workspace-apis.ts (shell port)
│  │  ├─ abstractions/provider/ # recipe-provider.ts (cross-boundary contract)
│  │  ├─ model/dtos/            # workspace.ts, specification.ts
│  │  ├─ model/vms/             # specification.ts
│  │  └─ stores/                # workspace-logic.ts, coverage-logic.ts
│  ├─ infrastructure/           # http/ (HttpClient), http-apis/, in-memory-apis/ + fixtures/, constants/
│  └─ presentation/
│     ├─ components/layout/     # AppLayout, AppTopbar, WorkspaceMenu, MobileNav, SearchCommand
│     ├─ components/pages/      # NotFoundPage, StagePlaceholderPage
│     ├─ components/ui/         # atoms/, molecules/, organisms/, index.ts
│     ├─ constants/ROUTES.ts
│     ├─ hooks/                 # usePagedListLogic.ts
│     ├─ theme/                 # ThemeProvider, useTheme
│     ├─ types/navigation.ts
│     └─ utils/cn.ts
├─ <boundary>/                  # development, software-architecture, system-design, workspace
│  ├─ index.ts                  # public API: routes + DTO/VMs + constants + helpers + store types
│  ├─ application/
│  │  ├─ abstractions/api/      # <x>-apis.ts (port)
│  │  ├─ constants/             # domain constants (`SCREAMING_SNAKE.ts`)
│  │  ├─ model/dtos/            # read models
│  │  ├─ model/vms/             # request models: zod schemas + *Request types
│  │  ├─ providers/             # provider implementations (owner side)
│  │  ├─ services/              # pure functions: mappers, pagination, prompts
│  │  ├─ stores/                # <x>-logic.ts (vanilla store factories)
│  │  └─ index.ts               # store types only
│  ├─ infrastructure/           # http-apis/, in-memory-apis/ + fixtures/, constants/
│  └─ presentation/
│     ├─ routes.tsx             # boundary sub-router, receives stores
│     ├─ hooks/                 # use<Name>Logic.ts
│     └─ components/            # pages/, templates/, organisms/, molecules/, atoms/
└─ wiring/                      # root boundary + layer top
   ├─ main.tsx                  # bootstrap: setupApp() + ThemeProvider + App
   ├─ App.tsx                   # BrowserRouter + AppRoutes
   ├─ routes.tsx                # route table, layout routes, lazy boundary routers
   ├─ setupApp.ts               # composition root, returns AppModules
   ├─ config.ts                 # API base URL (/api)
   ├─ style.css                 # Tailwind + daisyUI entry + global resets
   └─ modules/<boundary>/setup-<boundary>.tsx
```

The path is `boundary → layer → role`: `src/<boundary>/<layer>/<role>/<componentId>.<ext>`.
`shared` is the reserved shared boundary and the only place the `common` layer appears; the
outermost boundary is `composition` and its layer is `wiring` (the folder is `src/wiring/`).
There is no `features/` wrapper.

The workspace directory, model counts, and coverage are shell-level data: `shared`
owns the port and the single store, `wiring` creates it once, and both the top bar and
the dashboard feature consume it.

---

## 6. Component type catalog

Component types are roles, not folders. A role may appear in several areas; the area
decides the path.

### 6.1 Application layer

| Role | Path (boundary) | Contract |
| --- | --- | --- |
| API port | `application/abstractions/api/<x>-apis.ts` | Interface only. No React, no axios, no concrete types. |
| DTO | `application/model/dtos/<x>.ts` | Plain read model returned by the API (`*Dto` for payloads, `*Summary` for projections). No request types. |
| VM | `application/model/vms/<x>.ts` | Request models only: `CreateXSchema` / `UpdateXSchema` + `CreateXRequest` / `UpdateXRequest` (`z.infer`). Form-only schemas carry the `FormInput` suffix. |
| Value type | `shared/common/model/types/<x>.ts` | Enums, unions, literal maps. It sits in the `common` layer of the `shared` boundary. |
| Constants | `application/constants/<X>.ts` | Domain constants only (not URLs, not colours): `as const` arrays plus the derived union and guard. |
| Service | `application/services/<x>.ts` | Pure functions and mappers. No React, no HTTP, no state. |
| Store | `application/stores/<x>-logic.ts` | `createStore` from `zustand/vanilla`; state + async actions; `loading`, `errors`. |
| Store contract | `application/index.ts` | Store types only (`StoreApi<...>` / store interfaces). No DTOs, no helpers. |
| Provider contract | `shared/application/abstractions/provider/<x>-provider.ts` | The narrow cross-boundary read contract. It lives in the `application` layer of the `shared` boundary, uses only shared types, and names no boundary. |
| Provider | `application/providers/<x>-provider.ts` | The owning boundary implements the shared contract from its read models; `wiring` injects the instance into the consumer. |

Naming rule: the `Dto`/`Summary` distinction is read-only, and requests never live in
`model/dtos`. A `*Input` suffix is not used; validated requests are `*Request` in `vms`
and form models are `*FormInput`.

### 6.2 Infrastructure layer

| Role | Path (boundary) | Contract |
| --- | --- | --- |
| HTTP adapter | `infrastructure/http-apis/http<X>Apis.ts` | Implements the port through `HttpClient` + endpoint constants. |
| In-memory adapter | `infrastructure/in-memory-apis/inMemory<X>Apis.ts` | Implements the port with fixtures/localStorage. |
| Fixtures | `infrastructure/in-memory-apis/fixtures/<x>.ts` | Typed fixture data. No DTO duplication. |
| Endpoints | `infrastructure/constants/API_ENDPOINTS.ts` | URL builders only. |

### 6.3 Presentation layer

| Role | Path (boundary) | Contract |
| --- | --- | --- |
| Feature routes | `presentation/routes.tsx` | Receives `<Feature>Stores`; maps paths to pages. |
| Hook | `presentation/hooks/use<X>Logic.ts` | Bridges the store into props; owns form/navigation. |
| Page | `presentation/components/pages/<X>Page.tsx` | Smart. Receives `store`; calls hook; renders template. |
| Template | `presentation/components/templates/<X>.tsx` | Dumb. Props only. No store, no API, no navigation. |
| Organism | `presentation/components/organisms/<X>.tsx` | Feature-local composition of molecules/atoms. |
| Molecule | `presentation/components/molecules/<X>.tsx` | Small composition; props only. |

### 6.4 Shared and common roles

| Role | Path |
| --- | --- |
| UI atom / molecule / organism | `shared/presentation/components/ui/<level>/<X>.tsx` |
| UI barrel | `shared/presentation/components/ui/index.ts` |
| Theme provider / hook | `shared/presentation/theme/ThemeProvider.tsx` |
| HTTP client | `shared/infrastructure/http/httpClient.ts` |
| App shell | `shared/presentation/components/layout/AppLayout.tsx` |
| Top bar + workspace menu + mobile nav | `shared/presentation/components/layout/AppTopbar.tsx`, `WorkspaceMenu.tsx`, `MobileNav.tsx` |
| Workspace port / store | `shared/application/abstractions/api/workspace-apis.ts`, `shared/application/stores/workspace-logic.ts` |
| Workspace adapters | `shared/infrastructure/http-apis/httpWorkspaceApis.ts`, `shared/infrastructure/in-memory-apis/inMemoryWorkspaceApis.ts` |
| Route constants | `shared/presentation/constants/ROUTES.ts` |
| App entry | `wiring/main.tsx`, `wiring/App.tsx`, `wiring/routes.tsx` |
| Wiring | `wiring/config.ts`, `wiring/setupApp.ts`, `wiring/style.css`, `wiring/modules/<boundary>/setup-<boundary>.tsx` |

---

## 7. Bootstrap and dependency injection

```text
main.tsx
  └─ setupApp()
       ├─ new HttpClient(config.apiUrl)              // baseURL: /api
       ├─ workspaceApis = useFixtures ? InMemory : Http
       ├─ workspaceStore = createWorkspaceStore(workspaceApis)   // one for the app
       ├─ AppLayoutWithWorkspace = <AppLayout workspaceStore={workspaceStore} />
       ├─ WorkspaceRoutes = lazy(() => setupWorkspace(workspaceStore))
       └─ returns { appLayout, WorkspaceRoutes }
  └─ <ThemeProvider><App modules={modules} /></ThemeProvider>
       └─ BrowserRouter → routes.tsx
            └─ layout route (top bar + workspace menu + mobile nav)
                 ├─ index → lazy WorkspaceRoutes → OverviewPage(store)
                 └─ static stage routes (product, architecture, software, development)
```

Wiring rules:

- Only `wiring` may import from `service` or choose fixtures.
- Only `wiring` may call store factories.
- The workspace store is created once and shared by the top bar and the dashboard.
- Feature routes receive stores; pages receive stores; templates receive only props.
- Feature routers are loaded lazily so each boundary is its own chunk.
- `AppModules = Awaited<ReturnType<typeof setupApp>>` is the typed contract between
  `setupApp` and `routes.tsx`.

---

## 8. Data and state

### 8.1 Ports, DTOs, VMs

- The **port** is owned by the consumer boundary and reflects what the UI needs, not
  what the backend happens to expose. The HTTP adapter maps the backend shape to the DTO.
  The workspace port lives in the `shared` boundary because the shell and the dashboard share it.
- **DTO** = response shape. **VM** = request shape (zod). Never reuse a VM as a DTO.
- Shared request metadata (`PagingOptions`, `SortingOptions<T>`, `PageResult<T>`) lives
  in `shared/common/model/types`.

### 8.2 Store contract

Every store exposes:

```ts
interface XStore {
  // state
  loading: boolean;
  errors: ApplicationError[] | null;
  // data ...
  // actions
  load(): Promise<void>;
  clearErrors(): void;
}
```

- Stores are created with `createStore` from `zustand/vanilla` (not `create`).
- Stores never import React and never navigate. Navigation belongs to hooks.
- Stores never swallow errors: they set `errors` and keep the last successful data.
- The list variant adds `searchTerm`, `pagingOptions`, `sortingOptions`, `pageResult`.
- One store instance per app for shell data (`workspace`), one per feature for feature data;
  both are created in wiring.

### 8.3 Fixtures

Fixtures are part of the infrastructure layer, behind the same port:

```text
shared/infrastructure/in-memory-apis/fixtures/<x>.ts
```

Switch is explicit and local to wiring:

```ts
const useFixtures = import.meta.env.VITE_USE_FIXTURES === 'true';
const apis: WorkspaceApis = useFixtures
  ? new InMemoryWorkspaceApis()
  : new HttpWorkspaceApis(httpClient);
```

Rules:

- Fixtures use the same DTO types; never redefine shapes.
- No fixture data inside pages, hooks, or stores.
- When the real adapter lands, only the wiring switch changes.
- Read features use real adapters by default; fixtures are for offline demos and tests.

### 8.4 Errors

`ApplicationError { subject, message, params? }` is the single UI error shape. The HTTP
client normalizes axios, network, and non-JSON errors into `ApplicationError[]`. Pages
render them through `ErrorAlert`; forms map them to field errors when a subject matches
a field name (later phases).

---

## 9. Presentation rules

- **Page**: reads the store via a hook, handles layout, renders one template.
- **Template**: pure props, no hooks except local UI state, no data fetching.
- **Hook**: the only place that knows both the store and the router. Form state
  (`react-hook-form`) and zod resolver live here.
- **Organism/molecule**: compose shared atoms and daisyUI primitives; no business rules.
- Use semantic landmarks (`main`, `nav`, `header`, `section`), labelled controls, and
  keyboard-reachable actions. Icons that carry meaning get `aria-label` or a text label.
- Loading, empty, and error states are mandatory for every data-backed view.

Forms (later phases):

- `CreateXRequestSchema` / `UpdateXRequestSchema` in `model/vms`.
- `useForm` with `mode: 'onChange'` and `zodResolver`.
- Inputs come from the shared UI kit or daisyUI classes; no unlabeled fields.
- Submit buttons show `loading` and stay disabled while invalid or pending.

---

## 10. Visual system, shell and theming

The shell follows `all-pages.html`:

- A top app bar (brand, five primary links, search, workspace menu, theme toggle).
  There is no sidebar.
- The workspace menu is the single entry point for workspace-scoped pages: workspace
  overview, source files, assets, re-scan, open folder.
- On screens below `md`, the primary navigation moves to a fixed bottom bar.
- Dashboard content is a four-stage pipeline plus Modules, Features and Workspace panels.

Tokens:

- Dark is the canonical design: `#0b0e15` canvas, `#161b26` panel, `#a6f07b` accent,
  `#a99cff` violet, `#f0c184` amber.
- Light is the same system with paper panels, dark ink and a deeper green
  (`#4f9b2f`) for contrast.
- daisyUI themes `dark` (default) and `light` are declared with `@plugin
  "daisyui/theme"`; the product tokens are exposed as Tailwind colors
  (`bg-canvas`, `bg-panel`, `border-line`, `text-ink`, `text-muted`, `text-dim`,
  `text-brand`, `bg-brand-soft`, `text-violet`, `text-amber`).
- `data-theme` on `<html>` is the single switch. `ThemeProvider` persists it in
  `localStorage` (`codewise.theme`), and `index.html` sets it before React loads to
  prevent a flash. Dark is the fallback when no preference is stored.
- `ThemeToggle` is a 30px bordered icon button (`Sun`/`Moon`) that sits in the top bar
  next to the workspace menu.
- Components use semantic tokens; no hard-coded hex values. Both themes must be checked
  for every data view.

---

## 11. Mapping to the Codewise architecture model

The frontend module remains one module (`frontend`) with these layers:

| Layer | Kind | Dependencies |
| --- | --- | --- |
| `common` | bottom | - |
| `application` | regular | - |
| `infrastructure` | regular | `application` |
| `presentation` | regular | `application` |
| `wiring` | top | - |

Boundaries: `software-architecture`, `system-design`, `development`,
`workspace` (regular), plus `shared` (shared) and `composition` (root).

One path template per role: the boundary segment is `{{ cw.kebab_case boundaryId }}`, so a
single component type covers every boundary (including the `shared` boundary) and no area variants are
needed. Example path templates:

```scriban
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/stores/{{ cw.kebab_case componentId }}-logic.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/services/{{ cw.kebab_case componentId }}.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/constants/{{ componentId }}.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/abstractions/provider/{{ cw.kebab_case componentId }}-provider.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/abstractions/api/{{ cw.kebab_case componentId }}-apis.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/application/providers/{{ cw.kebab_case componentId }}-provider.ts
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/presentation/components/pages/{{ cw.pascal_case componentId }}.tsx
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/presentation/routes.tsx
Codewise.Ui/src/wiring/modules/{{ cw.kebab_case boundaryId }}/setup-{{ cw.kebab_case boundaryId }}.tsx
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/presentation/components/layout/{{ cw.pascal_case componentId }}.tsx
Codewise.Ui/src/{{ cw.kebab_case boundaryId }}/presentation/components/ui/atoms/{{ cw.pascal_case componentId }}.tsx
```

Capabilities mirror the product boundaries: one `frontendFeature` capability type with
slots for `port`, `httpAdapter`, `inMemoryAdapter`, `stores`, `routes`, `page`, and
`template`; one `frontendShell` capability for the composition root. Registering the
new components in `src/.codewise/architecture.json` is the final phase, because the
component content templates must reproduce the source files exactly.

---

## 12. Phase plan

| Phase | Scope | Acceptance |
| --- | --- | --- |
| **1** | Foundation: stack, tokens, top bar + workspace menu + mobile nav, search, `common`, `wiring`, dashboard overview, workspace page | `npm run build` passes; `/api/workspace`, `/api/architecture` and `/api/coverage` render real data; dark/light toggle works; no console errors |
| **2** | Architecture Design read hierarchy: module list, module detail, layer detail, specification tab, component-type placeholder | `npm run build` passes; module → layer navigation works with real GraphQL data; spec tab reads `/api/specifications`; no console errors on general pages |
| **3** | Component type detail page: General (edit name/kind), Specification (read + edit + create), Path template, Content template (both editable), Placeholders (read + declared-placeholder editor), Components + Completion panels | `npm run build` passes; `GET/PUT /api/component-types/...` and `GET/PUT /api/specifications/...` with SHA-256 concurrency; no console errors |
| **4** | Software Design: boundaries (screen 08); Architecture Design: capability types (screens 09/10); **component type creation** with basic info (id, name, kind) followed by edit-to-completion on the type page; **layer creation** with basic info (id, name, kind); boundary read + edit via the existing endpoints; capability types read-only | `npm run build` passes; `POST /api/component-types` and `POST /api/layers` reachable from the UI; boundary CRUD through `PUT /api/boundaries/...`; no console errors |
| **5** | Development: component catalog/detail, placeholder editor | `npm run build` passes; catalog search/filter/paging over real GraphQL data; `GET/PUT /api/components/...` and `GET/PUT /api/placeholder-values/...` with SHA-256 concurrency; no unhandled console errors (stale legacy placeholder assets surface as card-level errors) |
| **6** | Development capabilities + traceability | `npm run build` passes; capabilities tab search/paging; `PUT /api/capabilities/...` reachable; capability detail shows capability → component links |
| **7** | Source files, assets, verify dashboard; model registration | Source files and assets views; `verify` dashboard; **model registration deferred until the workspace owner supplies the rules** |
| **8** | Naming, provider and recipe pass: request models in `vms`, constants/services/providers, JSON-only placeholder values, feature barrels (recipes later moved to a workspace-level feature module) | `npm run build` passes; the UI and MCP exchange JSON; Development lists architecture recipes per boundary with the prompt; `dotnet test` passes |

Phase 1 is complete when the app builds, the shell renders, and the Workspace page loads
`/api/workspace` and `/api/architecture` through the port.

Phase 2 routes:

```text
/architecture
/architecture/:moduleId
/architecture/:moduleId/layers/:layerId
/architecture/:moduleId/layers/:layerId/types/:componentTypeId
```

The architecture feature (`software-architecture`) owns the model port, the
store, the specification cache and the read hierarchy. A missing specification
returns 404 from the host; the UI turns that into an empty state.

Phase 3 adds the full component type page on top of the REST component-design
endpoints:

- `GET /api/component-types/{architectureId}/{layerId}/{componentTypeId}` — the full
  read model (declared + effective placeholders, effective path template,
  component count, `isIncomplete`, inheritance notes). The General and
  Placeholders tabs and the Completion panel are driven by it.
- `GET .../path-template` and `GET .../content-template` — effective template
  assets with their SHA-256; the host answers 204 when no asset exists, which the
  adapter maps to `null`.
- `PUT .../path-template` and `PUT .../content-template` — Scriban writes with
  `expectedSha256` concurrency; a stale write is rejected with 409 and surfaced
  through `ErrorAlert`.
- `PUT /api/specifications/{**key}` — the shared Markdown write with
  `expectedSha256` concurrency. The `SpecificationEditor` organism serves the
  layer and component type pages: read view, edit form, and a create flow when
  no specification exists (the host answers 404 for a missing sidecar).
- `PUT /api/component-types/...` — name/kind metadata plus the declared
  placeholders, which travel unchanged when only metadata changes. The
  placeholders tab owns a recursive editor for declared placeholders
  (`UpdateComponentTypePlaceholdersSchema`): id, name, value type
  (`text`/`number`/`boolean`/`file`/`record`), `many`, and nested record fields up to
  the model's depth limit. Inherited placeholders stay read-only.

Forms follow section 9: `UpdateComponentType*` zod VMs live in
`application/model/vms/`, `useForm` with `zodResolver` lives in the feature
hooks, and the templates stay props-only. Component create/delete stay out of
scope (the HTTP API cannot create components; they come from MCP).

Phase 4 adds the software design and capability-type surfaces
(`system-design` and `software-architecture`) and the two
creation flows, organized as a drill-down:

- `/software` — a per-module dashboard: one row per module with the product
  boundaries its components use and a `Boundaries →` entry link.
- `/software/boundaries` — the product-wide boundary list. Rows are full-width
  with `child of …` and dependency notes, Root/Shared badges, and the modules
  that participate through component placement. `+ New boundary` opens
  `POST /api/boundaries`; boundaries are no longer created per module.
- `/architecture/capability-types[/:moduleId]` — the same pattern, read-only,
  with a per-row slot map.
- `/software/boundaries/:boundaryId` and
  `/architecture/capability-types/:moduleId/:capabilityTypeId` — the detail
  screens (09/10). Boundaries use `Overview / Software Design / …`; capability
  types use `Overview / Architecture Design / …`. The boundary detail lists the
  components across every module and links to Development with their own module.
- **New layer** dialog on the module page (`POST /api/layers`) and **New
  component type** dialog on the layer page (`POST /api/component-types`). Both
  take basic info (id, name, kind), create the item incomplete, and navigate to
  its detail page for edit-to-completion. The backend has no delete endpoints,
  so these writes are irreversible.

The `/api/architecture` fixed query returns `boundaries` at the architecture
root (not under a module) and includes `parentBoundaryId`, so the list can show
parent relationships without extra calls. Boundary participation per module is
derived from each component's `boundary` reference.

Store sharing decision: every stage that reads or edits the architecture model
(architecture design, software design, development) shares one
`createArchitectureDesignStore` instance created in `wiring/setupApp.ts`. One
cache, one refresh path, no double-fetch and no stale cross-stage reads. The
development stage adds its own `developmentStore` for component metadata and
placeholder values; only the model and the component-type declarations travel
through the shared architecture store.

Phase 5 adds the development stage (`development`):

- `/development` — the component catalog. Every module/layer/component type is
  flattened into one full-width list with a module filter, search and the shared
  Lexoria paginator (`SearchForm` + `PageSizeSelector` + `Pagination`). The tab
  strip carries the component and capability totals; capabilities themselves are
  the next phase. Component creation stays out of scope (MCP-only).
- `/development/:moduleId/:componentId` — the component detail (screen 12). The
  component is addressed by module + component id and resolved to its
  layer/component type through the shared architecture model.
  - **General**: component id/type/layer/boundary/name plus the tracked source
    file and stored value hashes. `PUT /api/components/{m}/{l}/{t}/{c}` edits the
    name and boundary; the architecture model is refreshed after a successful
    write so the catalog, breadcrumbs and boundary counts stay in sync.
  - **Specification**: the shared `SpecificationEditor` over the component's
    model key (`GET/PUT /api/specifications/{**key}` with SHA-256 concurrency).
  - **Source file**: read-only path and model hash. Drift verification and file
    content belong to the workspace source stage (phase 7).
  - **Placeholders**: the effective declarations come from the shared component
    type details; one `PlaceholderValueCard` per declaration.
- Placeholder values are read one at a time
  (`GET /api/placeholder-values/{m}/{c}/{p}`) so a stale asset only blocks its
  own card. Writes use `PUT` with the hash the card was read with; a 409 surfaces
  as a card-level error. The stored value is one JSON document (`{ id, value }`);
  multiline `file` values live in a conventional `file/` sidecar, and a record
  may not contain another record. The host accepts JSON input and returns the
  same canonical JSON for editing. The editor parses content into a typed
  value graph and renders declaration-driven inputs: text, number, boolean, file
  text, records, and lists (`many`) with add/remove. Root-level `many` scalars
  are read-only because the current host adapter stores them as a single scalar;
  records and nested lists are fully writable.
- The workspace in this repository was migrated to JSON placeholder documents.
  The legacy `.yaml` assets are removed; values whose declared shape is no longer
  storable (for example a record field of type record) are cleared from the model
  instead of being kept as unreadable assets. Template conformance uses its own
  fixture (`tests/Codewise.Application.Tests/Fixtures/workspace-template-values.json`).
- Fixtures: `InMemoryDevelopmentApis` derives component metadata from the shared
  architecture fixture and keeps placeholder values in memory.

Pagination is now shared: `shared/common/stores/paged-list-logic.ts` owns
the client-side list store (search + page size + `PageResult`, both reset to page
1), `shared/shared/services/paginate.ts` the pure slice, and
`shared/presentation/hooks/usePagedListLogic.ts` the React wiring. Architecture
design (component type components), software design (boundary used-by) and
development (component and capability catalogs) all use the same implementation.

Phase 6 adds the capability and product surfaces:

- **Development capabilities tab**: `/development` now switches between the
  component catalog and a capability catalog. The capability list flattens every
  module's capability types, shows the capability, its component/layer, the
  capability type and the filled slot, links the capability name to its component
  page and the `Type` action to the capability type page, and uses the shared
  search + page-size + paginator wiring. The module filter is shared by both tabs.
- **Capability editing**: the capability type page (`/architecture/capability-types/:m/:t`)
  gains `+ New capability` and a per-row edit action. The dialog edits name, slot
  and component; the component picker is restricted to the slot's required
  component type (the GraphQL slot query now includes the type's key). Writes go
  through `PUT /api/capabilities/{moduleId}/{capabilityTypeId}/{capabilityId}`
  (create-or-update, no delete endpoint), then the shared architecture model
  reloads.
- **Capabilities**: the capability type and capability pages show the
  capability → component links; component types link to Development; capability
  writes are upserts and there is no delete endpoint. Product Design features
  were removed from Codewise.
- **Fixtures**: `InMemoryArchitectureDesignApis.updateCapability` updates the
  fixture capability graph.

Phase 7 adds the workspace-area pages:

- **Source files** (`/workspace/files`): a searchable, paged list of every file in
  the coverage report (`GET /api/coverage?includeIgnored=`). Status cards
  (controlled/drifted/unverified/not registered/outside model/ignored) act as
  filters and are mirrored in the URL (`?status=drifted`); each row shows the
  path, owning component type/layer/module, hash and path-template mismatch, and
  registered components link to their Development detail. A `Show ignored`
  toggle refetches with `includeIgnored=true`.
- **Verify model** (`/workspace/verify`): the verification dashboard derived from
  the same report. It checks model/configuration load, ignore-rule parsing, path
  templates, source hashes, registered coverage and ignored registered files,
  with links into the filtered source-file list. The outcome is `Needs attention`
  until the model is registered against the current source tree.
- **Assets** (`/assets`): an asset browser for a selected model item
  (component type or component). It shows the item's specification
  (shared `SpecificationEditor`, editable in place); component types also expose
  the path and content templates (preview plus a link to the type page), and
  components expose their stored placeholder values (id + hash) with a link to
  the component page. Selection is kept in `?item=component-type:<m>/<l>/<t>` or
  `?item=component:<m>/<componentId>`.
- **Coverage store**: `shared/application/stores/coverage-logic.ts` fetches the
  detailed report lazily and is shared by Source files and Verify; the shell still
  uses the summary-only `workspaceStore`. `wiring` passes both to the
  workspace-area routes and the architecture store to the assets routes.
- **Model registration** is intentionally the final step. The UI and this
  document are complete first; the frontend module in `architecture.json` is then
  aligned with the new source tree (components, boundaries, content templates,
  hashes) after the workspace owner supplies the registration rules. Until then,
  Verify reports the current drift.

---

## 13. Review checklist

- [ ] No `fetch`/`axios` outside `shared/infrastructure/http`.
- [ ] No `service` import in `presentation`.
- [ ] No React, axios, `fetch`, `localStorage`, or DOM access in `application`.
- [ ] No store factory call outside `wiring`.
- [ ] No domain data in `useState`.
- [ ] Request models live in `model/vms` (`*Request`); `model/dtos` holds read models only.
- [ ] Constants, services, and providers follow §6.1; helpers are not left under `model/`.
- [ ] `application/index.ts` exports store types only.
- [ ] Placeholder values are JSON end to end; nothing in the UI parses YAML.
- [ ] Pages receive stores; templates receive props only.
- [ ] Every data view has loading, empty, and error states.
- [ ] Colors are daisyUI semantic tokens; both themes verified.
- [ ] New UI uses daisyUI + lucide before any custom implementation.
- [ ] Feature public surface is exported only through `<boundary>/index.ts`.

---

## 14. Phase 8: naming, provider and recipe pass

This phase aligns the implementation with the catalog above. It is a refactor with
no product-scope change.

### 14.1 Request models

- Every request shape left `model/dtos` and lives in `model/vms` as a zod schema
  and a `*Request` type: layers, modules, component types, capability types,
  capability slots, capabilities, boundaries, templates, components, placeholder
  values; workspace-level recipes live in their own feature module.
- The `*Input` suffix was removed. `*FormInput` is reserved for a form model that
  carries an id the transport does not (for example the capability dialog).
- Read models keep their `Dto`/`Summary` names; `WorkspaceInfo` became
  `WorkspaceDto`, `CoverageReport` became `CoverageReportDto`, and
  `SourceFileCoverageEntry` became `SourceFileCoverageDto`.
- Ports import request types from `model/vms`; adapters and stores never declare a
  second request shape.

### 14.2 Constants, services, providers

- `application/constants` now owns the domain vocabulary: placeholder value types,
  layer kinds, component type kinds, and the recipe prompt.
  Editors render their option lists from those arrays.
- `application/services` owns the pure helpers that used to sit under `model/`:
  `architecture-as-module`, `architecture-statistics`, `placeholder-value`,
  cache ids, and `recipe-prompt`. No new "model helper" role exists.
- The provider role is implemented end to end with the project convention: the
  contract lives in `shared/application/abstractions/provider`, the owning
  feature implements it (`recipes/application/providers/recipe-provider.ts`),
  and `wiring` injects the instance into Development. This is the first real
  provider and sets the pattern for future cross-boundary reads; it removes the
  consumer's dependency on the owner's store and DTOs.

### 14.3 JSON-only placeholder values

- `JsonPlaceholderValueFormat` replaces the YAML adapter in the host wiring. The
  API returns JSON text and accepts JSON; storage was already JSON.
- The YAML formatter moved to the test project as a fixture adapter for the
  binder tests. The UI no longer imports `js-yaml` or contains a YAML branch.
- `serializePlaceholderContent` writes JSON for every value kind, and
  `parsePlaceholderContent` parses JSON only. The declaration-driven editor
  renders the parsed graph, so text, numbers, booleans, records and lists keep
  their own inputs.

### 14.4 Barrels

- `<boundary>/application/index.ts` exports store types only.
- `<boundary>/index.ts` is the cross-feature surface: routes, the DTOs and
  request types consumers need, constants, helpers and store types.
- `shared/application/index.ts` exports the workspace and coverage store types.
- The generic `CreateDialog` moved to `shared/presentation/components/ui`.

### 14.5 Recipes

- Recipes are workspace-level change plans and live in their own feature module
  `src/modules/recipes` with routes `/recipes` and `/recipes/{recipeId}`. They
  are no longer owned by one architecture.
- The list page supports search, state/module overview and creating a recipe id.
  The detail page edits the state, the unified Markdown specification, the plan
  JSON (capabilities, components, actions, placement), stored placeholder values
  and displays the read-only check result.
- The plan never stores source code or templates; placeholder values use the
  shared engine with `{ id, sha256 }` references in the plan JSON.
- The detail page copies the prompt `Apply recipe {recipeId}`.
- Development consumes recipes through the shared provider. Its Recipes tab lists
  the workspace recipes affecting the selected module, grouped by module, links
  to the plan, and copies the prompt with `to module {moduleId}` appended.

### 14.6 Model registration

`src/.codewise/architectures/frontend.json` models the application-layer roles as
component types: `apiPort`, `dto`, `vm`, `constants`, `service`, `store`,
`storeContract`, `provider` and `providerContract` in the `application` layer, plus
`valueType` in the `common` layer. Every template starts with
`src/{{ cw.kebab_case boundaryId }}/`, so one
type covers every boundary, and stores end in `-logic.ts`. The role paths are
placeholders for the eventual per-component registration; the frontend module's components
are still registered after the workspace owner supplies the rules.

### 14.7 Specification as a shared concept

- `SpecificationDto` and `UpdateSpecificationRequest` live in
  `shared/application/model/{dtos,vms}`. Every boundary reads and writes
  specifications through that shared concept; no feature owns it and no consumer
  imports another boundary's application layer for it.
- `SpecificationEditor` is a shared UI organism
  (`shared/presentation/components/ui/organisms`), so the same editable surface
  serves layers, component types, components and boundaries.
- SHA-256 and its concurrency rule are an infrastructure concern: the HTTP
  adapter keeps the token returned by the last read and sends it on the next
  write. The UI models carry content only; no hash, `expectedSha256`, or 409
  handling appears in the application or presentation layers.
- The frontend workspace is temporarily ignored (`Codewise.Ui/` in
  `.codewise/ignore`) until its components are registered in the model.

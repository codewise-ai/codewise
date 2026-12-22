import type {
  ArchitectureModelDto,
  BoundaryBindingDto,
  CapabilityTypeDto,
  ComponentDto,
  ComponentTypeDto,
  LayerDto,
  ModelReferenceDto,
} from "../../../application/model/dtos/architecture-design";

function reference(id: string, name: string): ModelReferenceDto {
  return { id, name, key: `fixture/${id}` };
}

function binding(boundaryId: string): BoundaryBindingDto {
  return {
    id: boundaryId,
    name: boundaryId,
    key: `fixture/binding/${boundaryId}`,
    targetBoundaryId: boundaryId,
    target: reference(boundaryId, boundaryId),
  };
}

function component(
  id: string,
  name: string,
  boundaryId: string,
): ComponentDto {
  return {
    id,
    name,
    key: `fixture/component/${id}`,
    boundaryBinding: binding(boundaryId),
    boundary: reference(boundaryId, boundaryId),
    sourceFile: { path: `src/${id}.ts`, sha256: null },
    placeholderValues: [],
  };
}

function componentType(
  id: string,
  name: string,
  kind: "abstract" | "concrete",
  _boundaryId: string,
  components: ComponentDto[],
): ComponentTypeDto {
  return {
    id,
    name,
    key: `fixture/type/${id}`,
    kind,
    isIncomplete: false,
    requiresTemplate: false,
    filePathTemplate: `src/${id}.ts`,
    baseComponentType: null,
    placeholders: [],
    components,
  };
}

function layer(
  id: string,
  name: string,
  kind: "regular" | "bottom" | "top",
  dependencies: ModelReferenceDto[],
  componentTypes: ComponentTypeDto[],
): LayerDto {
  return {
    id,
    name,
    key: `fixture/layer/${id}`,
    kind,
    dependencies: dependencies.map((dependency) => ({
      id: dependency.id,
      name: dependency.name,
      kind: null,
    })),
    componentTypes,
  };
}

function capabilityType(
  id: string,
  name: string,
  slotIds: string[],
  capabilityNames: string[],
): CapabilityTypeDto {
  return {
    id,
    name,
    key: `fixture/capability-type/${id}`,
    cardinality: "many",
    slots: slotIds.map((slotId) => ({
      id: slotId,
      key: `fixture/slot/${slotId}`,
      optional: false,
      componentType: reference("component-type", "Component type"),
      placeholderValues: [],
    })),
    capabilities: capabilityNames.map((capabilityName) => ({
      id: capabilityName.toLowerCase().replace(/\s+/g, "-"),
      name: capabilityName,
      key: `fixture/capability/${capabilityName}`,
      components: [
        {
          slotId: slotIds[0] ?? "default",
          componentId: "component",
          layerId: "presentation",
          boundaryId: "internal",
          component: reference("component", "Component"),
          slot: { id: slotIds[0] ?? "default" },
          layer: reference("presentation", "Presentation"),
        },
      ],
    })),
  };
}

export const architectureDesignFixture: ArchitectureModelDto = {
  modules: [
    {
      id: "backend",
      name: "Backend",
      key: "fixture/module/backend",
      rootPath: ".",
      boundaries: [
        binding("application"),
        binding("domain"),
        binding("shared"),
        binding("composition"),
      ],
      layers: [
        layer("application", "Application", "regular", [], [
          componentType("use-case", "Use Case", "abstract", "application", [
            component("get-architecture", "GetArchitecture", "application"),
            component("create-boundary", "CreateBoundary", "application"),
          ]),
          componentType("query-handler", "Query Handler", "concrete", "application", [
            component("get-model", "GetModel", "application"),
          ]),
          componentType("port", "Port", "abstract", "shared", [
            component("model-store", "ModelStore", "shared"),
          ]),
        ]),
        layer("domain", "Domain", "regular", [], [
          componentType("entity", "Entity", "concrete", "domain", [
            component("module", "Module", "domain"),
            component("layer", "Layer", "domain"),
            component("boundary", "Boundary", "domain"),
          ]),
          componentType("value-object", "Value Object", "abstract", "domain", [
            component("identifier", "Identifier", "domain"),
            component("source-file", "SourceFile", "domain"),
          ]),
        ]),
        layer("infrastructure", "Infrastructure", "bottom", [], [
          componentType("repository-adapter", "Repository Adapter", "concrete", "domain", [
            component("json-repository", "JsonRepository", "domain"),
            component("file-store", "FileStore", "domain"),
          ]),
        ]),
        layer("composition", "Composition", "top", [], [
          componentType("web-host", "Web Host", "concrete", "composition", [
            component("codewise-web-host", "CodewiseWebHost", "composition"),
          ]),
        ]),
      ],
      capabilityTypes: [
        capabilityType("use-case", "Use Case", ["command", "query"], [
          "Create boundary",
          "Read model",
          "Register component",
        ]),
        capabilityType("repository", "Repository", ["store"], [
          "Architecture store",
          "Product store",
        ]),
      ],
    },
    {
      id: "frontend",
      name: "Frontend",
      key: "fixture/module/frontend",
      rootPath: ".",
      boundaries: [binding("internal")],
      layers: [
        layer("presentation", "Presentation", "regular", [], [
          componentType("page", "Page", "concrete", "internal", [
            component("overview-page", "OverviewPage", "internal"),
            component("module-detail-page", "ModuleDetailPage", "internal"),
            component("layer-detail-page", "LayerDetailPage", "internal"),
            component("workspace-page", "WorkspacePage", "internal"),
          ]),
          componentType("component", "Component", "concrete", "internal", [
            component("app-layout", "AppLayout", "internal"),
            component("app-topbar", "AppTopbar", "internal"),
            component("workspace-menu", "WorkspaceMenu", "internal"),
          ]),
        ]),
        layer("application", "Application", "regular", [], [
          componentType("store", "Store", "concrete", "internal", [
            component("workspace-store", "workspace-store", "internal"),
            component("architecture-design-store", "architecture-design-store", "internal"),
          ]),
        ]),
        layer("composition", "Composition", "top", [], [
          componentType("setup-module", "Setup Module", "concrete", "internal", [
            component("setup-app", "setupApp", "internal"),
          ]),
        ]),
      ],
      capabilityTypes: [
        capabilityType("feature-slice", "Feature Slice", ["page", "store"], [
          "Workspace overview",
          "Architecture design",
          "Development",
        ]),
      ],
    },
  ],
  boundaries: [
    {
      id: "application",
      name: "Application",
      key: "fixture/boundary/application",
      dependencies: [],
    },
    {
      id: "domain",
      name: "Domain",
      key: "fixture/boundary/domain",
      dependencies: [],
    },
    {
      id: "shared",
      name: "Shared",
      key: "fixture/boundary/shared",
      dependencies: [],
    },
    {
      id: "composition",
      name: "Composition",
      key: "fixture/boundary/composition",
      dependencies: [],
    },
    {
      id: "internal",
      name: "Internal",
      key: "fixture/boundary/internal",
      dependencies: [],
    },
    {
      id: "external",
      name: "External",
      key: "fixture/boundary/external",
      dependencies: [],
    },
  ],
};

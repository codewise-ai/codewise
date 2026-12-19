import type {
  BoundaryDto,
  CapabilityDto,
  CapabilityTypeDto,
  ComponentDto,
  ComponentTypeDto,
  LayerDto,
  ModuleDto,
} from "@/modules/software-architecture";

/** One component flattened from the module's layer/component-type hierarchy. */
export interface DevelopmentComponentItem {
  module: ModuleDto;
  layerId: string;
  layerName: string;
  componentTypeId: string;
  componentTypeName: string;
  component: ComponentDto;
}

/** One resolved component of a capability, with its location and source path. */
export interface DevelopmentCapabilityComponent {
  slotId: string;
  componentId: string;
  componentName: string;
  layerId: string;
  layerName: string;
  componentTypeId: string;
  componentTypeName: string;
  boundaryId: string;
  boundaryName: string;
  sourcePath: string | null;
}

/** One capability with its resolved component contributions. */
export interface DevelopmentCapabilityItem {
  module: ModuleDto;
  capabilityTypeId: string;
  capabilityTypeName: string;
  capabilityId: string;
  name: string;
  components: DevelopmentCapabilityComponent[];
}

/** A boundary bound to a module in System Design. */
export interface DevelopmentModuleBoundary {
  id: string;
  name: string;
}

/** One row of a capability folder tree, flattened in display order. */
export interface CapabilityTreeRow {
  kind: "folder" | "file";
  depth: number;
  name: string;
  path: string;
  component?: DevelopmentCapabilityComponent;
}

interface ComponentLocation {
  layer: LayerDto;
  componentType: ComponentTypeDto;
  component: ComponentDto;
}

function normalizePath(path: string): string[] {
  return path
    .replace(/\\/g, "/")
    .split("/")
    .map((segment) => segment.trim())
    .filter((segment) => segment.length > 0);
}

export function findDevelopmentModule(
  model: { modules: ModuleDto[] } | null | undefined,
  moduleId: string,
): ModuleDto | null {
  return model?.modules.find((module) => module.id === moduleId) ?? null;
}

export function moduleComponents(module: ModuleDto): DevelopmentComponentItem[] {
  const items: DevelopmentComponentItem[] = [];
  for (const layer of module.layers) {
    for (const componentType of layer.componentTypes) {
      for (const component of componentType.components) {
        items.push({
          module,
          layerId: layer.id,
          layerName: layer.name,
          componentTypeId: componentType.id,
          componentTypeName: componentType.name,
          component,
        });
      }
    }
  }
  return items;
}

export function moduleComponentCount(module: ModuleDto): number {
  return module.layers.reduce(
    (total, layer) =>
      total +
      layer.componentTypes.reduce(
        (layerTotal, componentType) =>
          layerTotal + componentType.components.length,
        0,
      ),
    0,
  );
}

export function moduleCapabilityCount(module: ModuleDto): number {
  return module.capabilityTypes.reduce(
    (total, capabilityType) => total + capabilityType.capabilities.length,
    0,
  );
}

/** Boundaries bound to the module in System Design, resolved against the catalog. */
export function moduleBoundaries(
  module: ModuleDto,
  catalogBoundaries: BoundaryDto[],
): DevelopmentModuleBoundary[] {
  const byId = new Map(
    catalogBoundaries.map((boundary) => [boundary.id, boundary]),
  );
  const seen = new Set<string>();
  const rows: DevelopmentModuleBoundary[] = [];

  for (const binding of module.boundaries) {
    const targetId = binding.targetBoundaryId;
    if (!targetId || seen.has(targetId)) {
      continue;
    }
    seen.add(targetId);
    const catalogBoundary = byId.get(targetId);
    rows.push({
      id: targetId,
      name: catalogBoundary?.name ?? binding.name ?? targetId,
    });
  }

  return rows;
}

function componentLocationIndex(
  module: ModuleDto,
): {
  byKey: Map<string, ComponentLocation>;
  byId: Map<string, ComponentLocation>;
} {
  const byKey = new Map<string, ComponentLocation>();
  const byId = new Map<string, ComponentLocation>();

  for (const layer of module.layers) {
    for (const componentType of layer.componentTypes) {
      for (const component of componentType.components) {
        const location = { layer, componentType, component };
        if (component.key) {
          byKey.set(component.key, location);
        }
        byKey.set(`${module.id}/${component.id}`, location);
        byId.set(component.id, location);
      }
    }
  }

  return { byKey, byId };
}

function resolveCapabilityComponents(
  module: ModuleDto,
  capability: CapabilityDto,
  catalogBoundaries: BoundaryDto[],
): DevelopmentCapabilityComponent[] {
  const { byKey, byId } = componentLocationIndex(module);
  const boundaryNames = new Map(
    catalogBoundaries.map((boundary) => [boundary.id, boundary.name]),
  );

  return capability.components.map((contribution) => {
    const location =
      (contribution.component.key
        ? byKey.get(contribution.component.key)
        : undefined) ??
      byKey.get(`${module.id}/${contribution.componentId}`) ??
      byId.get(contribution.componentId);

    const boundaryId = contribution.boundaryId;
    const boundaryName =
      location?.component.boundary.name ??
      boundaryNames.get(boundaryId) ??
      boundaryId;

    return {
      slotId: contribution.slotId,
      componentId: contribution.componentId,
      componentName:
        contribution.component.name ||
        location?.component.name ||
        contribution.componentId,
      layerId: location?.layer.id ?? contribution.layerId,
      layerName: location?.layer.name ?? contribution.layer?.name ?? "",
      componentTypeId: location?.componentType.id ?? "",
      componentTypeName: location?.componentType.name ?? "",
      boundaryId,
      boundaryName,
      sourcePath: location?.component.sourceFile?.path ?? null,
    };
  });
}

/** Flattens every capability of a module, resolving its components and paths. */
export function moduleCapabilities(
  module: ModuleDto,
  catalogBoundaries: BoundaryDto[],
): DevelopmentCapabilityItem[] {
  const items: DevelopmentCapabilityItem[] = [];

  for (const capabilityType of module.capabilityTypes) {
    for (const capability of capabilityType.capabilities) {
      items.push({
        module,
        capabilityTypeId: capabilityType.id,
        capabilityTypeName: capabilityType.name,
        capabilityId: capability.id,
        name: capability.name,
        components: resolveCapabilityComponents(
          module,
          capability,
          catalogBoundaries,
        ),
      });
    }
  }

  return items;
}

export function findModuleCapability(
  module: ModuleDto,
  catalogBoundaries: BoundaryDto[],
  capabilityTypeId: string,
  capabilityId: string,
): {
  capabilityType: CapabilityTypeDto;
  capability: CapabilityDto;
  item: DevelopmentCapabilityItem;
} | null {
  const item = moduleCapabilities(module, catalogBoundaries).find(
    (candidate) =>
      candidate.capabilityTypeId === capabilityTypeId &&
      candidate.capabilityId === capabilityId,
  );
  if (!item) {
    return null;
  }
  const capabilityType =
    module.capabilityTypes.find(
      (candidate) => candidate.id === capabilityTypeId,
    ) ?? null;
  const capability =
    capabilityType?.capabilities.find(
      (candidate) => candidate.id === capabilityId,
    ) ?? null;
  if (!capabilityType || !capability) {
    return null;
  }
  return { capabilityType, capability, item };
}

interface TreeFolder {
  folders: Map<string, TreeFolder>;
  files: Array<{ name: string; component: DevelopmentCapabilityComponent }>;
}

function createTreeFolder(): TreeFolder {
  return { folders: new Map(), files: [] };
}

/**
 * Builds a flattened folder tree from the components' source paths. Components
 * without a source path land under an `unmapped/` folder.
 */
export function buildCapabilityTree(
  components: DevelopmentCapabilityComponent[],
): CapabilityTreeRow[] {
  const root = createTreeFolder();

  for (const component of components) {
    const parsed = component.sourcePath
      ? normalizePath(component.sourcePath)
      : [];
    const segments =
      parsed.length > 0
        ? parsed
        : [
            "unmapped",
            component.componentName || component.componentId || "component",
          ];

    const folders = segments.slice(0, -1);
    const fileName = segments[segments.length - 1] ?? component.componentId;
    let cursor = root;
    let path = "";
    for (const folder of folders) {
      path = path ? `${path}/${folder}` : folder;
      let next = cursor.folders.get(folder);
      if (!next) {
        next = createTreeFolder();
        cursor.folders.set(folder, next);
      }
      cursor = next;
    }
    cursor.files.push({ name: fileName, component });
  }

  const rows: CapabilityTreeRow[] = [];

  const visit = (folder: TreeFolder, depth: number, prefix: string) => {
    const folderNames = [...folder.folders.keys()].sort((left, right) =>
      left.localeCompare(right),
    );
    for (const name of folderNames) {
      const path = prefix ? `${prefix}/${name}` : name;
      rows.push({ kind: "folder", depth, name, path });
      visit(folder.folders.get(name)!, depth + 1, path);
    }

    const files = folder.files.slice().sort((left, right) => {
      const byName = left.name.localeCompare(right.name);
      return byName !== 0
        ? byName
        : left.component.componentId.localeCompare(right.component.componentId);
    });
    for (const file of files) {
      const path = prefix ? `${prefix}/${file.name}` : file.name;
      rows.push({
        kind: "file",
        depth,
        name: file.name,
        path,
        component: file.component,
      });
    }
  };

  visit(root, 0, "");
  return rows;
}

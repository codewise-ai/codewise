import type { DevelopmentApis } from "../../application/abstractions/api/development-apis";
import type {
  ComponentDetailsDto,
  PlaceholderValueDto,
} from "../../application/model/dtos/development";
import type { UpdateComponentRequest } from "../../application/model/vms/component";
import type { UpdatePlaceholderValueRequest } from "../../application/model/vms/placeholder-value";

/**
 * The slice of the architecture fixture the demo adapter needs. Keeping it
 * structural avoids a cross-feature fixture import inside the feature.
 */
export interface DevelopmentFixtureModel {
  boundaries: Array<{ id: string; name: string }>;
  modules: Array<{
    id: string;
    name: string;
    boundaries: Array<{
      id: string;
      name: string;
      targetBoundaryId: string;
    }>;
    layers: Array<{
      id: string;
      name: string;
      componentTypes: Array<{
        id: string;
        name: string;
        components: Array<{
          id: string;
          name: string;
          boundaryBinding?: { id: string; name: string } | null;
          boundary: { id: string; name: string };
          sourceFile?: { path: string; sha256?: string | null } | null;
        }>;
      }>;
    }>;
  }>;
}

interface FixtureLocation {
  module: DevelopmentFixtureModel["modules"][number];
  layer: DevelopmentFixtureModel["modules"][number]["layers"][number];
  componentType: DevelopmentFixtureModel["modules"][number]["layers"][number]["componentTypes"][number];
  component: DevelopmentFixtureModel["modules"][number]["layers"][number]["componentTypes"][number]["components"][number];
}

/**
 * Offline adapter behind `VITE_USE_FIXTURES=true`. Component metadata comes from
 * the shared architecture fixture; placeholder values live in memory.
 */
export class InMemoryDevelopmentApis implements DevelopmentApis {
  private readonly values = new Map<string, PlaceholderValueDto>();
  private readonly overrides = new Map<
    string,
    { name: string; boundaryBindingId: string }
  >();

  constructor(private readonly model: DevelopmentFixtureModel) {}

  async getComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ): Promise<ComponentDetailsDto | null> {
    const location = this.find(moduleId, componentId);
    if (
      !location ||
      location.layer.id !== layerId ||
      location.componentType.id !== componentTypeId
    ) {
      return null;
    }

    return this.toDetails(location);
  }

  async updateComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    input: UpdateComponentRequest,
  ): Promise<ComponentDetailsDto> {
    const location = this.find(moduleId, componentId);
    if (
      !location ||
      location.layer.id !== layerId ||
      location.componentType.id !== componentTypeId
    ) {
      throw new Error(
        `Component '${componentId}' does not exist in the fixture model.`,
      );
    }

    this.overrides.set(this.key(moduleId, layerId, componentTypeId, componentId), {
      name: input.name,
      boundaryBindingId: input.boundaryBindingId,
    });

    return this.toDetails(location);
  }

  async getPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<PlaceholderValueDto> {
    return (
      this.values.get(
        this.valueKey(moduleId, layerId, componentTypeId, componentId, placeholderId),
      ) ?? {
        placeholderId,
        content: null,
        sha256: null,
      }
    );
  }

  async setPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
    update: UpdatePlaceholderValueRequest,
  ): Promise<PlaceholderValueDto> {
    const key = this.valueKey(
      moduleId,
      layerId,
      componentTypeId,
      componentId,
      placeholderId,
    );
    const existing = this.values.get(key);
    if (
      update.expectedSha256 !== null &&
      existing?.sha256 !== update.expectedSha256
    ) {
      throw new Error(
        "The placeholder value changed in the meantime; reload and retry.",
      );
    }

    const stored: PlaceholderValueDto = {
      placeholderId,
      content: update.content,
      sha256: fakeSha(update.content),
    };
    this.values.set(key, stored);
    return stored;
  }

  private find(moduleId: string, componentId: string): FixtureLocation | null {
    const module = this.model.modules.find((item) => item.id === moduleId);
    if (!module) {
      return null;
    }

    for (const layer of module.layers) {
      for (const componentType of layer.componentTypes) {
        const component = componentType.components.find(
          (item) => item.id === componentId,
        );
        if (component) {
          return { module, layer, componentType, component };
        }
      }
    }

    return null;
  }

  private toDetails(location: FixtureLocation): ComponentDetailsDto {
    const override = this.overrides.get(
      this.key(
        location.module.id,
        location.layer.id,
        location.componentType.id,
        location.component.id,
      ),
    );
    const bindingId =
      override?.boundaryBindingId ??
      location.component.boundaryBinding?.id ??
      location.component.boundary.id;
    const binding = location.module.boundaries.find(
      (item) => item.id === bindingId,
    );
    const boundaryTargetId =
      binding?.targetBoundaryId ?? location.component.boundary.id;
    const boundary =
      this.model.boundaries.find((item) => item.id === boundaryTargetId) ?? {
        id: boundaryTargetId,
        name: boundaryTargetId,
      };

    return {
      moduleId: location.module.id,
      moduleName: location.module.name,
      layerId: location.layer.id,
      layerName: location.layer.name,
      componentTypeId: location.componentType.id,
      componentTypeName: location.componentType.name,
      componentId: location.component.id,
      name: override?.name ?? location.component.name,
      boundaryId: binding?.id ?? bindingId,
      boundaryName: binding?.name ?? boundary.name,
      boundaryTargetId: boundary.id,
      sourcePath: location.component.sourceFile?.path ?? null,
      sourceSha256: location.component.sourceFile?.sha256 ?? null,
      placeholderValues: [...this.values.entries()]
        .filter(([key]) =>
          key.startsWith(`${location.module.id}/${location.component.id}/`),
        )
        .map(([, value]) => ({
          id: value.placeholderId,
          sha256: value.sha256 ?? "",
        })),
    };
  }

  private key(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ): string {
    return `${moduleId}/${layerId}/${componentTypeId}/${componentId}`;
  }

  private valueKey(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ): string {
    return `${this.key(moduleId, layerId, componentTypeId, componentId)}/${placeholderId}`;
  }
}

function fakeSha(content: string): string {
  let hash = 0;
  for (let index = 0; index < content.length; index += 1) {
    hash = (hash * 31 + content.charCodeAt(index)) >>> 0;
  }

  return hash.toString(16).padStart(8, "0").repeat(4).toUpperCase();
}

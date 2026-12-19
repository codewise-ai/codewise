import type {
  ComponentTypeDto,
  LayerDto,
  ModuleDto,
} from "../model/dtos/architecture-design";

export function componentTypeComponentCount(
  componentType: ComponentTypeDto,
): number {
  return componentType.components.length;
}

export function layerComponentTypes(layer: LayerDto): ComponentTypeDto[] {
  return layer.componentTypes;
}

export function layerComponentCount(layer: LayerDto): number {
  return layer.componentTypes.reduce(
    (total, componentType) => total + componentType.components.length,
    0,
  );
}

export function moduleComponentTypes(
  module: ModuleDto,
): ComponentTypeDto[] {
  return module.layers.flatMap((layer) => layer.componentTypes);
}

export function moduleComponentCount(module: ModuleDto): number {
  return moduleComponentTypes(module).reduce(
    (total, componentType) => total + componentType.components.length,
    0,
  );
}

export function moduleStatistics(module: ModuleDto) {
  const boundaryIds = new Set<string>();
  for (const layer of module.layers) {
    for (const componentType of layer.componentTypes) {
      for (const component of componentType.components) {
        boundaryIds.add(component.boundary.id);
      }
    }
  }

  return {
    layers: module.layers.length,
    boundaries: boundaryIds.size,
    componentTypes: moduleComponentTypes(module).length,
    capabilityTypes: module.capabilityTypes.length,
    components: moduleComponentCount(module),
  };
}

export function layerStatistics(layer: LayerDto) {
  return {
    componentTypes: layer.componentTypes.length,
    components: layerComponentCount(layer),
  };
}

export function modelStatistics(modules: ModuleDto[]) {
  return {
    modules: modules.length,
    layers: modules.reduce((total, module) => total + module.layers.length, 0),
    componentTypes: modules.reduce(
      (total, module) => total + moduleComponentTypes(module).length,
      0,
    ),
    capabilityTypes: modules.reduce(
      (total, module) => total + module.capabilityTypes.length,
      0,
    ),
  };
}

function encodeSegment(segment: string): string {
  return encodeURIComponent(segment);
}

function componentTypePath(
  moduleId: string,
  layerId: string,
  componentTypeId: string,
): string {
  return `/component-types/${encodeSegment(moduleId)}/${encodeSegment(
    layerId,
  )}/${encodeSegment(componentTypeId)}`;
}

function capabilityTypePath(
  moduleId: string,
  capabilityTypeId: string,
): string {
  return `/capability-types/${encodeSegment(moduleId)}/${encodeSegment(
    capabilityTypeId,
  )}`;
}

export const API_ENDPOINTS = {
  ARCHITECTURE: "/architecture",
  ARCHITECTURES: "/architectures",
  architectures: "/architectures",
  architecture: (architectureId: string) =>
    `/architectures/${encodeSegment(architectureId)}`,
  deleteModule: (moduleId: string) => `/modules/${encodeSegment(moduleId)}`,
  layer: (architectureId: string, layerId: string) =>
    `/layers/${encodeSegment(architectureId)}/${encodeSegment(layerId)}`,
  deleteLayer: (architectureId: string, layerId: string) =>
    `/layers/${encodeSegment(architectureId)}/${encodeSegment(layerId)}`,
  deleteComponentType: (
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ) => componentTypePath(architectureId, layerId, componentTypeId),
  deleteBoundary: (boundaryId: string) => `/boundaries/${encodeSegment(boundaryId)}`,
  modules: "/modules",
  capabilityTypes: "/capability-types",
  capabilityType: (moduleId: string, capabilityTypeId: string) =>
    capabilityTypePath(moduleId, capabilityTypeId),
  capabilityTypeSlots: (moduleId: string, capabilityTypeId: string) =>
    `${capabilityTypePath(moduleId, capabilityTypeId)}/slots`,
  capabilityTypeSlot: (
    moduleId: string,
    capabilityTypeId: string,
    slotId: string,
  ) =>
    `${capabilityTypePath(moduleId, capabilityTypeId)}/slots/${encodeSegment(
      slotId,
    )}`,
  specification: (key: string) =>
    `/specifications/${key
      .split("/")
      .map((segment) => encodeURIComponent(segment))
      .join("/")}`,
  componentType: componentTypePath,
  componentTypes: "/component-types",
  layers: "/layers",
  boundaries: "/boundaries",
  boundary: (boundaryId: string) =>
    `/boundaries/${encodeSegment(boundaryId)}`,
  moduleBoundaries: (moduleId: string) =>
    `/modules/${encodeSegment(moduleId)}/boundaries`,
  moduleBoundary: (moduleId: string, bindingId: string) =>
    `/modules/${encodeSegment(moduleId)}/boundaries/${encodeSegment(bindingId)}`,
  capability: (
    moduleId: string,
    capabilityTypeId: string,
    capabilityId: string,
  ) =>
    `/capabilities/${encodeSegment(moduleId)}/${encodeSegment(
      capabilityTypeId,
    )}/${encodeSegment(capabilityId)}`,
  componentTypePathTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => `${componentTypePath(moduleId, layerId, componentTypeId)}/path-template`,
  componentTypeContentTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) =>
    `${componentTypePath(moduleId, layerId, componentTypeId)}/content-template`,
  componentTypeSample: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => `${componentTypePath(moduleId, layerId, componentTypeId)}/sample`,
  componentTypePreview: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => `${componentTypePath(moduleId, layerId, componentTypeId)}/preview`,
} as const;


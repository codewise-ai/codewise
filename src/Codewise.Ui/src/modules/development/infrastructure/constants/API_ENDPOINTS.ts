function encodeSegment(segment: string): string {
  return encodeURIComponent(segment);
}

export const API_ENDPOINTS = {
  component: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ) =>
    `/components/${encodeSegment(moduleId)}/${encodeSegment(
      layerId,
    )}/${encodeSegment(componentTypeId)}/${encodeSegment(componentId)}`,
  placeholderValue: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ) =>
    `/placeholder-values/${encodeSegment(moduleId)}/${encodeSegment(
      layerId,
    )}/${encodeSegment(componentTypeId)}/${encodeSegment(
      componentId,
    )}/${encodeSegment(placeholderId)}`,
} as const;

/** Composite id of one component type cache entry (module/layer/type). */
export function componentTypeCacheId(
  moduleId: string,
  layerId: string,
  componentTypeId: string,
) {
  return `${moduleId}/${layerId}/${componentTypeId}`;
}

/** Composite id of one component cache entry (module/layer/type/component). */
export function componentCacheId(
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  componentId: string,
) {
  return `${moduleId}/${layerId}/${componentTypeId}/${componentId}`;
}

/** Composite id of one placeholder value of a component. */
export function placeholderCacheId(
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  componentId: string,
  placeholderId: string,
) {
  return `${moduleId}/${layerId}/${componentTypeId}/${componentId}/${placeholderId}`;
}

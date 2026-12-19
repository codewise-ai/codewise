export function componentHref(
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  componentId: string,
): string {
  return [
    "/development",
    encodeURIComponent(moduleId),
    encodeURIComponent(layerId),
    encodeURIComponent(componentTypeId),
    encodeURIComponent(componentId),
  ].join("/");
}

export function moduleComponentsHref(moduleId: string): string {
  return `/development/${encodeURIComponent(moduleId)}/components`;
}

export function moduleCapabilitiesHref(moduleId: string): string {
  return `/development/${encodeURIComponent(moduleId)}/capabilities`;
}

export function capabilityFolderHref(
  moduleId: string,
  capabilityTypeId: string,
  capabilityId: string,
): string {
  return `${moduleCapabilitiesHref(moduleId)}/${encodeURIComponent(
    capabilityTypeId,
  )}/${encodeURIComponent(capabilityId)}`;
}

export function developmentArchitectureHref(architectureId: string): string {
  return `/architecture/${encodeURIComponent(architectureId)}`;
}

export function developmentBoundaryHref(boundaryId: string): string {
  return `/system/boundaries/${encodeURIComponent(boundaryId)}`;
}

export function developmentCapabilityTypeHref(
  moduleId: string,
  architectureId: string | null | undefined,
  capabilityTypeId: string,
): string {
  const ownerId = architectureId || moduleId;
  return `/architecture/${encodeURIComponent(
    ownerId,
  )}/capability-types/${encodeURIComponent(capabilityTypeId)}`;
}

export function shortSha(sha: string | null | undefined): string {
  if (!sha) {
    return "no hash";
  }

  return `${sha.slice(0, 8).toLowerCase()}…`;
}

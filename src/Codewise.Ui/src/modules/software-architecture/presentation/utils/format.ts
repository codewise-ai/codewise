import type { LayerDto } from "../../application/model/dtos/architecture-design";

export function titleCase(value?: string | null): string {
  if (!value) {
    return "";
  }

  return value.charAt(0).toUpperCase() + value.slice(1).toLowerCase();
}

export function dependencyLabel(layer: LayerDto): string {
  if (layer.dependencies.length === 0) {
    return "no explicit dependencies";
  }

  return `depends on ${layer.dependencies.map((item) => item.name).join(", ")}`;
}

export function layerSubtitle(layer: LayerDto): string {
  return `${titleCase(layer.kind) || "Regular"} · ${dependencyLabel(layer)}`;
}

export function moduleHref(moduleId: string): string {
  return `/system/${encodeURIComponent(moduleId)}`;
}

export function architectureHref(architectureId: string): string {
  return `/architecture/${encodeURIComponent(architectureId)}`;
}

export function layerHref(architectureId: string, layerId: string): string {
  return `${architectureHref(architectureId)}/layers/${encodeURIComponent(layerId)}`;
}

export function componentTypeHref(
  architectureId: string,
  layerId: string,
  componentTypeId: string,
): string {
  return `${layerHref(architectureId, layerId)}/types/${encodeURIComponent(componentTypeId)}`;
}

export function capabilityTypesListHref(architectureId?: string): string {
  return architectureId
    ? `${architectureHref(architectureId)}/capability-types`
    : "/architecture";
}

export function capabilityTypeHref(
  moduleId: string,
  capabilityTypeId: string,
): string {
  return `${capabilityTypesListHref(moduleId)}/${encodeURIComponent(capabilityTypeId)}`;
}

/** Slot fill stats of one capability type. */
export function slotFillStats(capabilityType: {
  slots: Array<{ id: string }>;
  capabilities: Array<{ components: Array<{ slotId: string }> }>;
}): { slots: number; filled: number } {
  const slots = capabilityType.slots.length;
  const filled = capabilityType.slots.filter((slot) =>
    capabilityType.capabilities.some((capability) =>
      capability.components.some((component) => component.slotId === slot.id),
    ),
  ).length;

  return { slots, filled };
}

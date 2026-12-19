export function boundariesListHref(): string {
  return "/system/boundaries";
}

export function boundaryHref(boundaryId: string): string {
  return `/system/boundaries/${encodeURIComponent(boundaryId)}`;
}

export function moduleHrefForSoftware(moduleId: string): string {
  return `/system/${encodeURIComponent(moduleId)}`;
}

export function formatModelingValue(value: unknown): string {
  if (value === null || value === undefined) {
    return "null";
  }

  if (typeof value === "string") {
    return value;
  }

  if (typeof value === "number" || typeof value === "boolean") {
    return String(value);
  }

  if (Array.isArray(value) && value.every((item) => typeof item === "string")) {
    return value.join(", ");
  }

  try {
    return JSON.stringify(value);
  } catch {
    return String(value);
  }
}

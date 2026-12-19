import type { BadgeColor } from "@/modules/shared/presentation/components/ui";

export const COVERAGE_STATUSES = [
  "all",
  "controlled",
  "drifted",
  "unverified",
  "unregistered",
  "unmodeled",
  "ignored",
] as const;

export type CoverageStatusFilter = (typeof COVERAGE_STATUSES)[number];

export function isCoverageStatus(value: string | null): value is CoverageStatusFilter {
  return value !== null && (COVERAGE_STATUSES as readonly string[]).includes(value);
}

export function coverageStatus(
  status: string | null | undefined,
  expected: boolean,
): string {
  if (status) {
    return status;
  }

  return expected ? "unverified" : "unmodeled";
}

export function coverageStatusLabel(status: string): string {
  switch (status) {
    case "controlled":
      return "Controlled";
    case "drifted":
      return "Drifted";
    case "unverified":
      return "Unverified";
    case "unregistered":
      return "Not registered";
    case "unmodeled":
      return "Outside model";
    case "ignored":
      return "Ignored";
    default:
      return status;
  }
}

export function coverageStatusColor(status: string): BadgeColor {
  switch (status) {
    case "controlled":
      return "success";
    case "drifted":
      return "warning";
    case "unverified":
      return "secondary";
    case "unregistered":
      return "neutral";
    case "ignored":
      return "ghost";
    default:
      return "neutral";
  }
}

export function coverageStatusDot(status: string): string {
  switch (status) {
    case "controlled":
      return "bg-brand";
    case "drifted":
      return "bg-amber";
    case "unverified":
      return "bg-violet";
    case "unregistered":
      return "bg-muted";
    default:
      return "bg-dim";
  }
}

export function shortHash(sha: string | null | undefined): string {
  if (!sha) {
    return "no hash";
  }

  return `${sha.slice(0, 8).toLowerCase()}…`;
}

export function sourceFilesHref(status?: CoverageStatusFilter): string {
  return status && status !== "all"
    ? `/workspace/files?status=${encodeURIComponent(status)}`
    : "/workspace/files";
}

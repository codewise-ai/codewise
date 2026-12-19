import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import type { ModuleDto } from "@/modules/software-architecture";

export interface ModuleSoftwareStats {
  boundaries: number;
  root: number;
  shared: number;
}

export function moduleSoftwareStats(module: ModuleDto): ModuleSoftwareStats {
  const boundaries = module.boundaries;
  const root = boundaries.filter(
    (boundary) => boundary.targetBoundaryId === "composition",
  ).length;
  const shared = boundaries.filter(
    (boundary) => boundary.targetBoundaryId === "shared",
  ).length;

  return {
    boundaries: boundaries.length,
    root,
    shared,
  };
}

/** Overview dashboard: one row per module with its software-design stats. */
export function useSoftwareOverviewLogic(
  store: StoreApi<ArchitectureDesignStore>,
) {
  const state = useStore(store);
  const modules = state.model?.modules ?? [];

  return {
    modules,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

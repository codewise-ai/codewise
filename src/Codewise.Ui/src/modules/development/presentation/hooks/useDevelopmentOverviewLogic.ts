import { useCallback, useEffect, useMemo } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  moduleBoundaries,
  moduleCapabilityCount,
  moduleComponentCount,
  type DevelopmentModuleBoundary,
} from "../../application/services/development-model";

export interface DevelopmentModuleOverviewItem {
  moduleId: string;
  name: string;
  architectureId: string;
  architectureName: string;
  componentCount: number;
  capabilityCount: number;
  boundaries: DevelopmentModuleBoundary[];
}

export function useDevelopmentOverviewLogic(
  store: StoreApi<ArchitectureDesignStore>,
) {
  const state = useStore(store);

  useEffect(() => {
    if (state.architectures === null) {
      void state.loadArchitectures();
    }
  }, [state.architectures, state.loadArchitectures]);

  const modules = useMemo<DevelopmentModuleOverviewItem[]>(() => {
    const architectures = state.architectures ?? [];
    const architectureNames = new Map(
      architectures.map((architecture) => [architecture.id, architecture.name]),
    );
    const catalogBoundaries = state.model?.boundaries ?? [];

    return (state.model?.modules ?? []).map((module) => {
      const architectureId = module.architectureId ?? module.id;
      return {
        moduleId: module.id,
        name: module.name,
        architectureId,
        architectureName: architectureNames.get(architectureId) ?? architectureId,
        componentCount: moduleComponentCount(module),
        capabilityCount: moduleCapabilityCount(module),
        boundaries: moduleBoundaries(module, catalogBoundaries),
      };
    });
  }, [state.model, state.architectures]);

  const reload = useCallback(() => {
    void store.getState().load();
  }, [store]);

  return {
    modules,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
    reload,
  };
}

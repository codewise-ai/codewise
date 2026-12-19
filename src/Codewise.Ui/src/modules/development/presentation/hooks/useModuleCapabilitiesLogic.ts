import { useCallback, useEffect, useMemo, useState } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  findDevelopmentModule,
  moduleCapabilities,
} from "../../application/services/development-model";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";
import type { FilterOption } from "./useModuleComponentsLogic";

export interface CapabilityFilters {
  capabilityType: string;
  boundary: string;
  componentType: string;
}

const DEFAULT_FILTERS: CapabilityFilters = {
  capabilityType: "all",
  boundary: "all",
  componentType: "all",
};

export function useModuleCapabilitiesLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
) {
  const state = useStore(store);
  const module = useMemo(
    () => findDevelopmentModule(state.model, moduleId),
    [state.model, moduleId],
  );
  const catalogBoundaries = useMemo(
    () => state.model?.boundaries ?? [],
    [state.model],
  );
  const allCapabilities = useMemo(
    () => (module ? moduleCapabilities(module, catalogBoundaries) : []),
    [module, catalogBoundaries],
  );
  const [filters, setFilters] = useState<CapabilityFilters>(DEFAULT_FILTERS);

  const capabilityTypeOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allCapabilities) {
      if (!seen.has(item.capabilityTypeId)) {
        seen.set(item.capabilityTypeId, item.capabilityTypeName);
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allCapabilities]);

  const boundaryOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allCapabilities) {
      for (const component of item.components) {
        if (component.boundaryId && !seen.has(component.boundaryId)) {
          seen.set(component.boundaryId, component.boundaryName);
        }
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allCapabilities]);

  const componentTypeOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allCapabilities) {
      for (const component of item.components) {
        if (!component.componentTypeId) {
          continue;
        }
        const value = `${component.layerId}::${component.componentTypeId}`;
        if (!seen.has(value)) {
          seen.set(value, component.componentTypeName);
        }
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allCapabilities]);

  const filteredCapabilities = useMemo(
    () =>
      allCapabilities.filter((item) => {
        if (
          filters.capabilityType !== "all" &&
          item.capabilityTypeId !== filters.capabilityType
        ) {
          return false;
        }
        if (
          filters.boundary !== "all" &&
          !item.components.some(
            (component) => component.boundaryId === filters.boundary,
          )
        ) {
          return false;
        }
        if (
          filters.componentType !== "all" &&
          !item.components.some(
            (component) =>
              `${component.layerId}::${component.componentTypeId}` ===
              filters.componentType,
          )
        ) {
          return false;
        }
        return true;
      }),
    [allCapabilities, filters],
  );

  const list = usePagedListLogic(filteredCapabilities, {
    filter: (item, term) =>
      item.name.toLowerCase().includes(term) ||
      item.capabilityId.toLowerCase().includes(term) ||
      item.capabilityTypeName.toLowerCase().includes(term) ||
      item.capabilityTypeId.toLowerCase().includes(term) ||
      item.module.name.toLowerCase().includes(term) ||
      item.components.some(
        (component) =>
          component.componentName.toLowerCase().includes(term) ||
          component.componentId.toLowerCase().includes(term) ||
          component.componentTypeName.toLowerCase().includes(term) ||
          component.componentTypeId.toLowerCase().includes(term) ||
          component.boundaryName.toLowerCase().includes(term) ||
          component.boundaryId.toLowerCase().includes(term) ||
          component.slotId.toLowerCase().includes(term) ||
          component.layerName.toLowerCase().includes(term) ||
          (component.sourcePath?.toLowerCase().includes(term) ?? false),
      ),
  });

  useEffect(() => {
    setFilters(DEFAULT_FILTERS);
    list.setSearchTerm("");
    // Reset only when navigating to another module.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [moduleId]);

  const updateFilters = useCallback(
    (patch: Partial<CapabilityFilters>) => {
      setFilters((current) => ({ ...current, ...patch }));
      list.onPageChange(1);
    },
    [list],
  );

  const clearFilters = useCallback(() => {
    setFilters(DEFAULT_FILTERS);
    list.setSearchTerm("");
    list.onPageChange(1);
  }, [list]);

  const reload = useCallback(() => {
    void store.getState().load();
  }, [store]);

  return {
    module,
    moduleId,
    totalCapabilities: allCapabilities.length,
    capabilityTypeCount: new Set(
      allCapabilities.map((item) => item.capabilityTypeId),
    ).size,
    list,
    filters,
    options: {
      capabilityTypes: capabilityTypeOptions,
      boundaries: boundaryOptions,
      componentTypes: componentTypeOptions,
    },
    updateFilters,
    clearFilters,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
    reload,
  };
}

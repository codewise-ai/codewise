import { useCallback, useEffect, useMemo, useState } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  findDevelopmentModule,
  moduleComponents,
} from "../../application/services/development-model";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";

export interface ComponentFilters {
  componentType: string;
  boundary: string;
  layer: string;
}

const DEFAULT_FILTERS: ComponentFilters = {
  componentType: "all",
  boundary: "all",
  layer: "all",
};

export interface FilterOption {
  value: string;
  label: string;
}

export function useModuleComponentsLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
) {
  const state = useStore(store);
  const module = useMemo(
    () => findDevelopmentModule(state.model, moduleId),
    [state.model, moduleId],
  );
  const allItems = useMemo(
    () => (module ? moduleComponents(module) : []),
    [module],
  );
  const [filters, setFilters] = useState<ComponentFilters>(DEFAULT_FILTERS);

  const componentTypeOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allItems) {
      const value = `${item.layerId}::${item.componentTypeId}`;
      if (!seen.has(value)) {
        seen.set(value, item.componentTypeName);
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allItems]);

  const boundaryOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allItems) {
      if (!seen.has(item.component.boundary.id)) {
        seen.set(item.component.boundary.id, item.component.boundary.name);
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allItems]);

  const layerOptions = useMemo<FilterOption[]>(() => {
    const seen = new Map<string, string>();
    for (const item of allItems) {
      if (!seen.has(item.layerId)) {
        seen.set(item.layerId, item.layerName);
      }
    }
    return [...seen.entries()].map(([value, label]) => ({ value, label }));
  }, [allItems]);

  const filteredItems = useMemo(
    () =>
      allItems.filter((item) => {
        if (
          filters.componentType !== "all" &&
          `${item.layerId}::${item.componentTypeId}` !== filters.componentType
        ) {
          return false;
        }
        if (
          filters.boundary !== "all" &&
          item.component.boundary.id !== filters.boundary
        ) {
          return false;
        }
        if (filters.layer !== "all" && item.layerId !== filters.layer) {
          return false;
        }
        return true;
      }),
    [allItems, filters],
  );

  const list = usePagedListLogic(filteredItems, {
    filter: (item, term) =>
      item.component.name.toLowerCase().includes(term) ||
      item.component.id.toLowerCase().includes(term) ||
      item.componentTypeName.toLowerCase().includes(term) ||
      item.componentTypeId.toLowerCase().includes(term) ||
      item.component.boundary.name.toLowerCase().includes(term) ||
      item.component.boundary.id.toLowerCase().includes(term) ||
      item.layerName.toLowerCase().includes(term) ||
      item.layerId.toLowerCase().includes(term) ||
      (item.component.sourceFile?.path.toLowerCase().includes(term) ?? false),
  });

  useEffect(() => {
    setFilters(DEFAULT_FILTERS);
    list.setSearchTerm("");
    // Reset only when navigating to another module.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [moduleId]);

  const updateFilters = useCallback(
    (patch: Partial<ComponentFilters>) => {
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
    totalComponents: allItems.length,
    componentTypeCount: componentTypeOptions.length,
    layerCount: module?.layers.length ?? 0,
    list,
    filters,
    options: {
      componentTypes: componentTypeOptions,
      boundaries: boundaryOptions,
      layers: layerOptions,
    },
    updateFilters,
    clearFilters,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
    reload,
  };
}

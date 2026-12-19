import { useCallback, useEffect, useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  UpdateBoundarySchema,
  type UpdateBoundaryRequest,
} from "@/modules/software-architecture";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";

export type BoundaryTab = "general" | "specification" | "capabilities";

export interface BoundaryUsage {
  id: string;
  name: string;
  componentTypeName: string;
  layerName: string;
  moduleId: string;
  moduleName: string;
}

/**
 * A boundary is product-level: it is read from `model.boundaries`, not from a module.
 * The modules that use it are derived from component placement.
 */
export function useBoundaryDetailLogic(
  store: StoreApi<ArchitectureDesignStore>,
  boundaryId: string,
) {
  const state = useStore(store);
  const [tab, setTab] = useState<BoundaryTab>("general");
  const [editing, setEditing] = useState(false);
  const [savingBoundary, setSavingBoundary] = useState(false);
  const [savingSpecification, setSavingSpecification] = useState(false);

  const modules = state.model?.modules ?? [];
  const boundary =
    state.model?.boundaries.find((item) => item.id === boundaryId) ?? null;

  const { loadBoundaryDetails, loadSpecification } = state;

  useEffect(() => {
    setTab("general");
    setEditing(false);
  }, [boundaryId]);

  useEffect(() => {
    if (boundary && !(boundaryId in state.boundaryDetails)) {
      void loadBoundaryDetails(boundaryId);
    }
  }, [boundary, boundaryId, state.boundaryDetails, loadBoundaryDetails]);

  const details = state.boundaryDetails[boundaryId] ?? null;
  const detailsLoading =
    state.boundaryDetailsLoadingKey === boundaryId && details === null;
  const detailsError = state.boundaryDetailsErrors[boundaryId] ?? null;
  const saveError = state.boundarySaveErrors[boundaryId] ?? null;

  // Boundaries live in the product catalog, so the specification key is `@BOUNDARIES/{id}`.
  const boundaryKey = useMemo(
    () => (boundary ? boundary.key ?? `@BOUNDARIES/${boundaryId}` : null),
    [boundary, boundaryId],
  );

  useEffect(() => {
    if (tab === "specification" && boundaryKey) {
      void loadSpecification(boundaryKey);
    }
  }, [tab, boundaryKey, loadSpecification]);

  const specification = boundaryKey
    ? state.specifications[boundaryKey]
    : undefined;
  const specificationLoading =
    boundaryKey !== null && state.specificationLoadingKey === boundaryKey;
  const specificationError = boundaryKey
    ? state.specificationErrors[boundaryKey] ?? null
    : null;
  const specificationSaveError = boundaryKey
    ? state.specificationSaveErrors[boundaryKey] ?? null
    : null;

  const boundaryForm = useForm<UpdateBoundaryRequest>({
    resolver: zodResolver(UpdateBoundarySchema),
    mode: "onChange",
    values: useMemo(
      () =>
        details
          ? {
              name: details.name,
              dependencies: details.dependencies.map(
                (dependency) => dependency.id,
              ),
            }
          : undefined,
      [details],
    ),
  });

  const updateBoundary = useCallback(
    async (input: UpdateBoundaryRequest) => {
      setSavingBoundary(true);
      try {
        const saved = await store.getState().updateBoundary(boundaryId, {
          name: input.name,
          dependencies: input.dependencies,
        });
        if (saved) {
          setEditing(false);
        }

        return saved;
      } finally {
        setSavingBoundary(false);
      }
    },
    [store, boundaryId],
  );

  const onBoundarySubmit = boundaryForm.handleSubmit(async (values) => {
    await updateBoundary(values);
  });

  const saveSpecification = useCallback(
    async (input: UpdateSpecificationRequest) => {
      if (!boundaryKey) {
        return false;
      }

      setSavingSpecification(true);
      try {
        return await store.getState().saveSpecification(boundaryKey, {
          content: input.content,
        });
      } finally {
        setSavingSpecification(false);
      }
    },
    [boundaryKey, store],
  );

  const usedBy: BoundaryUsage[] = useMemo(
    () =>
      modules.flatMap((module) =>
        module.layers.flatMap((layer) =>
          layer.componentTypes.flatMap((componentType) =>
            componentType.components
              .filter((component) => component.boundary.id === boundaryId)
              .map((component) => ({
                id: component.id,
                name: component.name,
                componentTypeName: componentType.name,
                layerName: layer.name,
                moduleId: module.id,
                moduleName: module.name,
              })),
          ),
        ),
      ),
    [modules, boundaryId],
  );

  // Modules that use the boundary, one row each, derived from component placement.
  const usedByModules = useMemo(() => {
    const counts = new Map<string, { id: string; name: string; count: number }>();
    for (const usage of usedBy) {
      const current = counts.get(usage.moduleId) ?? {
        id: usage.moduleId,
        name: usage.moduleName,
        count: 0,
      };
      current.count += 1;
      counts.set(usage.moduleId, current);
    }

    return [...counts.values()].sort((left, right) =>
      left.name.localeCompare(right.name),
    );
  }, [usedBy]);

  // The Used-by panel is a paged, searchable list (Lexoria pattern).
  const usedByList = usePagedListLogic(usedBy, {
    filter: (item, term) =>
      item.name.toLowerCase().includes(term) ||
      item.componentTypeName.toLowerCase().includes(term) ||
      item.moduleName.toLowerCase().includes(term),
  });

  return {
    boundary,
    details,
    detailsLoading,
    detailsError,
    saveError,
    boundaryForm,
    onBoundarySubmit,
    savingBoundary,
    editing,
    setEditing,
    specification,
    specificationLoading,
    specificationError,
    specificationSaveError,
    saveSpecification,
    savingSpecification,
    usedBy,
    usedByModules,
    usedByList,
    boundaries: state.model?.boundaries ?? [],
    tab,
    setTab,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

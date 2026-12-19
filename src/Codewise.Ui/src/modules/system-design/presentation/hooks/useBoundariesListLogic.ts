import { useCallback, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";
import type { CreateBoundaryFormInput } from "../components/organisms/CreateBoundaryDialog";
import { boundaryHref } from "../utils/format";

export interface BoundaryListRow {
  id: string;
  name: string;
  dependenciesText: string;
  moduleCount: number;
  moduleNames: string;
  reserved: boolean;
}

const RESERVED_BOUNDARY_IDS = new Set(["shared", "composition"]);

export function isReservedBoundary(boundaryId: string): boolean {
  return RESERVED_BOUNDARY_IDS.has(boundaryId);
}

/**
 * The boundary catalog is product-level (`boundaries.json`), so the list never picks a
 * module. Module usage is derived from component placement and shown as a link list. The
 * reserved Shared and Composition boundaries are implicit in every module, so they are
 * listed after the product boundaries with their own style.
 */
export function useBoundariesListLogic(
  store: StoreApi<ArchitectureDesignStore>,
) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [creating, setCreating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [errorScope, setErrorScope] = useState<string | null>(null);

  const modules = state.model?.modules ?? [];
  const boundaries = state.model?.boundaries ?? [];

  const rows: BoundaryListRow[] = useMemo(() => {
    const usage = new Map<string, string[]>();
    for (const module of modules) {
      for (const binding of module.boundaries) {
        const names = usage.get(binding.targetBoundaryId) ?? [];
        if (!names.includes(module.name)) {
          names.push(module.name);
        }
        usage.set(binding.targetBoundaryId, names);
      }
    }

    const boundaryNames = new Map(
      boundaries.map((boundary) => [boundary.id, boundary.name]),
    );

    return boundaries
      .map((boundary) => {
        const reserved = isReservedBoundary(boundary.id);
        const moduleNames = usage.get(boundary.id) ?? [];
        const parentName = boundary.parentBoundaryId
          ? boundaryNames.get(boundary.parentBoundaryId) ?? null
          : null;
        const dependencyNames = boundary.dependencies
          .map((dependency) => dependency.name)
          .join(", ");

        return {
          id: boundary.id,
          name: boundary.name,
          moduleCount: moduleNames.length,
          moduleNames: moduleNames.join(", "),
          reserved,
          dependenciesText:
            reserved
              ? [
                  "implicit in every module",
                  dependencyNames
                    ? `depends on ${dependencyNames}`
                    : "no dependencies",
                ].join(" · ")
              : [
                  parentName ? `child of ${parentName}` : null,
                  dependencyNames ? `depends on ${dependencyNames}` : "no dependencies",
                  moduleNames.length > 0
                    ? `used in ${moduleNames.join(", ")}`
                    : "used in no module",
                ]
                  .filter(Boolean)
                  .join(" · "),
        };
      })
      .sort(
        (left, right) =>
          Number(left.reserved) - Number(right.reserved) ||
          left.name.localeCompare(right.name),
      );
  }, [modules, boundaries]);

  // Client-side list: search, page size and the page slice live in the shared store.
  const list = usePagedListLogic(rows, {
    filter: (row, term) =>
      row.name.toLowerCase().includes(term) ||
      row.id.toLowerCase().includes(term) ||
      row.moduleNames.toLowerCase().includes(term) ||
      (row.dependenciesText ?? "").toLowerCase().includes(term),
  });

  const createBoundary = useCallback(
    async (input: CreateBoundaryFormInput) => {
      setSaving(true);
      setErrorScope("boundary");
      try {
        const boundary = await store.getState().createBoundary({
          boundaryId: input.boundaryId,
          name: input.name,
          parentBoundaryId: null,
        });
        if (boundary) {
          setCreating(false);
          navigate(boundaryHref(boundary.boundaryId));
          return true;
        }

        return false;
      } finally {
        setSaving(false);
      }
    },
    [store, navigate],
  );

  const creationError = errorScope
    ? state.creationErrors[errorScope] ?? null
    : null;

  return {
    modules,
    rows: list.pageResult.items,
    totalCount: list.pageResult.totalItemsCount,
    allCount: boundaries.length,
    pageIndex: list.pageResult.pageIndex,
    pageSize: list.pageResult.pageSize,
    searchTerm: list.searchTerm,
    setSearchTerm: list.setSearchTerm,
    onPageChange: list.onPageChange,
    onPageSizeChange: list.onPageSizeChange,
    creating,
    setCreating,
    saving,
    creationError,
    createBoundary,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

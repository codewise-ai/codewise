import { useEffect, useMemo } from "react";
import { useSearchParams } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { CoverageStore } from "@/modules/shared/application";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";
import type { SourceFileCoverageDto } from "@/modules/shared/application/model/dtos/workspace";
import {
  coverageStatus,
  isCoverageStatus,
  type CoverageStatusFilter,
} from "../utils/format";

export function useSourceFilesLogic(store: StoreApi<CoverageStore>) {
  const state = useStore(store);
  const [searchParams, setSearchParams] = useSearchParams();

  const statusParam = searchParams.get("status");
  const status: CoverageStatusFilter = isCoverageStatus(statusParam)
    ? statusParam
    : "all";

  useEffect(() => {
    if (!state.report && !state.loading) {
      void store.getState().load();
    }
  }, [state.report, state.loading, store]);

  const filtered = useMemo(() => {
    const files = state.report?.files ?? [];
    if (status === "all") {
      return files;
    }

    return files.filter(
      (file) => coverageStatus(file.status, file.expected) === status,
    );
  }, [state.report, status]);

  const list = usePagedListLogic(filtered, {
    filter: (file: SourceFileCoverageDto, term) =>
      file.path.toLowerCase().includes(term) ||
      (file.componentTypeName ?? "").toLowerCase().includes(term) ||
      (file.moduleName ?? "").toLowerCase().includes(term) ||
      (file.layerName ?? "").toLowerCase().includes(term) ||
      (file.componentName ?? "").toLowerCase().includes(term) ||
      coverageStatus(file.status, file.expected).includes(term),
  });

  const setStatus = (next: CoverageStatusFilter) => {
    const params = new URLSearchParams(searchParams);
    if (next === "all") {
      params.delete("status");
    } else {
      params.set("status", next);
    }
    setSearchParams(params, { replace: true });
  };

  const summary = state.report?.summary;
  const counts: Record<CoverageStatusFilter, number> = {
    all: summary?.totalFiles ?? 0,
    controlled: summary?.controlled ?? 0,
    drifted: summary?.drifted ?? 0,
    unverified: summary?.unverified ?? 0,
    unregistered: summary?.unregistered ?? 0,
    unmodeled: summary?.unmodeled ?? 0,
    ignored: summary?.ignored ?? 0,
  };

  return {
    report: state.report,
    summary,
    counts,
    status,
    setStatus,
    list,
    includeIgnored: state.includeIgnored,
    setIncludeIgnored: (includeIgnored: boolean) =>
      void store.getState().setIncludeIgnored(includeIgnored),
    reload: () => void store.getState().load(),
    loading: state.loading,
    errors: state.errors,
  };
}

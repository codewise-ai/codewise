import { useCallback } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";

export function useWorkspaceLogic(store: StoreApi<WorkspaceStore>) {
  const state = useStore(store);

  const reload = useCallback(() => {
    void state.load();
  }, [state.load]);

  return {
    workspace: state.workspace,
    summary: state.summary,
    coverage: state.coverage,
    loadedAt: state.loadedAt,
    loading: state.loading,
    errors: state.errors,
    reload,
    clearErrors: state.clearErrors,
  };
}

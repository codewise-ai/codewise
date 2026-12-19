import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { WorkspaceApis } from "../abstractions/api/workspace-apis";
import type {
  ArchitectureDto,
  CoverageDto,
  WorkspaceDto,
} from "../model/dtos/workspace";

export interface WorkspaceStore {
  workspace: WorkspaceDto | null;
  summary: ArchitectureDto | null;
  coverage: CoverageDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  loadedAt: string | null;

  load: () => Promise<void>;
  clearErrors: () => void;
}

export function createWorkspaceStore(
  apis: WorkspaceApis,
): StoreApi<WorkspaceStore> {
  const store = createStore<WorkspaceStore>((set) => ({
    workspace: null,
    summary: null,
    coverage: null,
    loading: false,
    errors: null,
    loadedAt: null,

    load: async () => {
      set({ loading: true, errors: null });

      try {
        const [workspaceResult, summaryResult, coverageResult] =
          await Promise.allSettled([
            apis.getWorkspace(),
            apis.getArchitectureDto(),
            apis.getCoverage(),
          ]);

        if (workspaceResult.status === "rejected") {
          throw workspaceResult.reason;
        }

        if (summaryResult.status === "rejected") {
          throw summaryResult.reason;
        }

        set({
          workspace: workspaceResult.value,
          summary: summaryResult.value,
          coverage:
            coverageResult.status === "fulfilled" ? coverageResult.value : null,
          loading: false,
          loadedAt: new Date().toISOString(),
        });
      } catch (error) {
        set({ errors: toApplicationErrors(error), loading: false });
      }
    },

    clearErrors: () => set({ errors: null }),
  }));

  void store.getState().load();

  return store;
}

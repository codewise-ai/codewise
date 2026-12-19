import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { WorkspaceApis } from "../abstractions/api/workspace-apis";
import type { CoverageReportDto } from "../model/dtos/workspace";

/**
 * Lazy per-file coverage report shared by the source-files and verify pages.
 * The shell only needs the summary, so this store fetches the full report on
 * demand and keeps the last successful result while a refresh is running.
 */
export interface CoverageStore {
  report: CoverageReportDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  includeIgnored: boolean;

  load: (includeIgnored?: boolean) => Promise<void>;
  setIncludeIgnored: (includeIgnored: boolean) => Promise<void>;
  clearErrors: () => void;
}

export function createCoverageStore(
  apis: WorkspaceApis,
): StoreApi<CoverageStore> {
  const store = createStore<CoverageStore>((set, get) => ({
    report: null,
    loading: false,
    errors: null,
    includeIgnored: false,

    load: async (includeIgnored) => {
      const nextIncludeIgnored = includeIgnored ?? get().includeIgnored;
      set({
        loading: true,
        errors: null,
        includeIgnored: nextIncludeIgnored,
      });

      try {
        const report = await apis.getCoverageReportDto(nextIncludeIgnored);
        set({ report, loading: false });
      } catch (error) {
        set({ errors: toApplicationErrors(error), loading: false });
      }
    },

    setIncludeIgnored: async (includeIgnored) => {
      await get().load(includeIgnored);
    },

    clearErrors: () => set({ errors: null }),
  }));

  return store;
}

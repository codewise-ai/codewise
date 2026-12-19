import type { StoreApi } from "zustand/vanilla";
import { Route, Routes } from "react-router-dom";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import type { CoverageStore } from "@/modules/shared/application";
import type { WorkspaceStore } from "@/modules/shared/application";
import { AssetsPage } from "./components/pages/AssetsPage";
import { OverviewPage } from "./components/pages/OverviewPage";
import { SourceFilesPage } from "./components/pages/SourceFilesPage";
import { VerifyPage } from "./components/pages/VerifyPage";
import { WorkspacePage } from "./components/pages/WorkspacePage";

export function WorkspaceRoutes({ store }: { store: StoreApi<WorkspaceStore> }) {
  return (
    <Routes>
      <Route index element={<OverviewPage store={store} />} />
    </Routes>
  );
}

/** Workspace area pages below `/workspace` (the overview is the index). */
export function WorkspaceAreaRoutes({
  workspaceStore,
  coverageStore,
}: {
  workspaceStore: StoreApi<WorkspaceStore>;
  coverageStore: StoreApi<CoverageStore>;
}) {
  return (
    <Routes>
      <Route index element={<WorkspacePage store={workspaceStore} />} />
      <Route path="files" element={<SourceFilesPage store={coverageStore} />} />
      <Route path="verify" element={<VerifyPage store={coverageStore} />} />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

/** The asset browser is a workspace-area page but lives at `/assets`. */
export function AssetsRoutes({
  architectureStore,
}: {
  architectureStore: StoreApi<ArchitectureDesignStore>;
}) {
  return (
    <Routes>
      <Route
        index
        element={<AssetsPage architectureStore={architectureStore} />}
      />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { useWorkspaceLogic } from "../../hooks/useWorkspaceLogic";
import { OverviewTemplate } from "../templates/OverviewTemplate";

export interface OverviewPageProps {
  store: StoreApi<WorkspaceStore>;
}

export function OverviewPage({ store }: OverviewPageProps) {
  const logic = useWorkspaceLogic(store);

  return (
    <OverviewTemplate
      workspace={logic.workspace}
      summary={logic.summary}
      coverage={logic.coverage}
      loadedAt={logic.loadedAt}
      loading={logic.loading}
      errors={logic.errors}
      onRefresh={logic.reload}
    />
  );
}

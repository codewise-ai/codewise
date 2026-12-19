import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { useWorkspaceLogic } from "../../hooks/useWorkspaceLogic";
import { WorkspaceTemplate } from "../templates/WorkspaceTemplate";

export interface WorkspacePageProps {
  store: StoreApi<WorkspaceStore>;
}

export function WorkspacePage({ store }: WorkspacePageProps) {
  const logic = useWorkspaceLogic(store);

  return (
    <WorkspaceTemplate
      workspace={logic.workspace}
      coverage={logic.coverage}
      loading={logic.loading}
      errors={logic.errors}
      onRescan={logic.reload}
    />
  );
}

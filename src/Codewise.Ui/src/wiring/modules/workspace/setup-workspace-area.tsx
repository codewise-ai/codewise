import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { CoverageStore } from "@/modules/shared/application";
import type { WorkspaceStore } from "@/modules/shared/application";
import { WorkspaceAreaRoutes } from "@/modules/workspace";

export function setupWorkspaceArea(
  workspaceStore: StoreApi<WorkspaceStore>,
  coverageStore: StoreApi<CoverageStore>,
): ReactElement {
  return (
    <WorkspaceAreaRoutes
      workspaceStore={workspaceStore}
      coverageStore={coverageStore}
    />
  );
}

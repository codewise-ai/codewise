import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { WorkspaceRoutes } from "@/modules/workspace";

export function setupWorkspace(store: StoreApi<WorkspaceStore>): ReactElement {
  return <WorkspaceRoutes store={store} />;
}

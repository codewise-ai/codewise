import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { SoftwareDesignRoutes } from "@/modules/system-design/presentation/routes";

export function setupSoftwareDesign(
  store: StoreApi<ArchitectureDesignStore>,
): ReactElement {
  return <SoftwareDesignRoutes store={store} />;
}
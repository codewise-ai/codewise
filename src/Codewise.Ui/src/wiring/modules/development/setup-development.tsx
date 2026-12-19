import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { DevelopmentStore } from "@/modules/development/application/stores/development-logic";
import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { DevelopmentRoutes } from "@/modules/development/presentation/routes";

export function setupDevelopment(
  architectureStore: StoreApi<ArchitectureDesignStore>,
  developmentStore: StoreApi<DevelopmentStore>,
): ReactElement {
  return (
    <DevelopmentRoutes
      architectureStore={architectureStore}
      developmentStore={developmentStore}
    />
  );
}

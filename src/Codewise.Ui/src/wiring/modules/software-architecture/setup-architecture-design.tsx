import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  ArchitectureCatalogRoutes,
  ArchitectureDesignRoutes,
} from "@/modules/software-architecture";

export function setupArchitectureDesign(
  store: StoreApi<ArchitectureDesignStore>,
): ReactElement {
  return <ArchitectureDesignRoutes store={store} />;
}

export function setupArchitectureCatalog(
  store: StoreApi<ArchitectureDesignStore>,
): ReactElement {
  return <ArchitectureCatalogRoutes store={store} />;
}

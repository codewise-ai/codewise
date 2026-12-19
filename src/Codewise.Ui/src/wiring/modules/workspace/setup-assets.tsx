import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { AssetsRoutes } from "@/modules/workspace";

export function setupAssets(
  architectureStore: StoreApi<ArchitectureDesignStore>,
): ReactElement {
  return <AssetsRoutes architectureStore={architectureStore} />;
}

import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useDevelopmentOverviewLogic } from "../../hooks/useDevelopmentOverviewLogic";
import { DevelopmentOverviewTemplate } from "../templates/DevelopmentOverviewTemplate";

export function DevelopmentOverviewPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const logic = useDevelopmentOverviewLogic(store);

  return (
    <DevelopmentOverviewTemplate
      modules={logic.modules}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
      onRetry={logic.reload}
    />
  );
}

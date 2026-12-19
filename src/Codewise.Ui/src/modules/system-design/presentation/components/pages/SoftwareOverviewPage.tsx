import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useSoftwareOverviewLogic } from "../../hooks/useSoftwareOverviewLogic";
import { SoftwareOverviewTemplate } from "../templates/SoftwareOverviewTemplate";

export function SoftwareOverviewPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const logic = useSoftwareOverviewLogic(store);

  return (
    <SoftwareOverviewTemplate
      modules={logic.modules}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

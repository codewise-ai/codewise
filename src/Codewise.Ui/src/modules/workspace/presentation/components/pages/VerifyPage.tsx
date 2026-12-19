import type { StoreApi } from "zustand/vanilla";

import type { CoverageStore } from "@/modules/shared/application";
import { useVerifyLogic } from "../../hooks/useVerifyLogic";
import { VerifyTemplate } from "../templates/VerifyTemplate";

export function VerifyPage({ store }: { store: StoreApi<CoverageStore> }) {
  const logic = useVerifyLogic(store);

  return (
    <VerifyTemplate
      checks={logic.checks}
      hasFailures={logic.hasFailures}
      coveragePercent={logic.coveragePercent}
      summary={logic.summary ?? null}
      loading={logic.loading}
      reportLoaded={logic.report !== null}
      errors={logic.errors}
      onReload={logic.reload}
    />
  );
}

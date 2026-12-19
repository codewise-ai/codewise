import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useCapabilityFolderLogic } from "../../hooks/useCapabilityFolderLogic";
import { developmentCapabilityTypeHref } from "../../utils/format";
import { CapabilityFolderTemplate } from "../templates/CapabilityFolderTemplate";

export function CapabilityFolderPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const {
    moduleId = "",
    capabilityTypeId = "",
    capabilityId = "",
  } = useParams();
  const logic = useCapabilityFolderLogic(
    store,
    moduleId,
    capabilityTypeId,
    capabilityId,
  );

  return (
    <CapabilityFolderTemplate
      moduleId={moduleId}
      moduleName={logic.module?.name ?? moduleId}
      capabilityTypeId={capabilityTypeId}
      capabilityId={capabilityId}
      capability={logic.capability}
      capabilityTypeName={
        logic.capability?.capabilityTypeName ??
        logic.capabilityType?.name ??
        capabilityTypeId
      }
      capabilityTypeHref={
        logic.module
          ? developmentCapabilityTypeHref(
              moduleId,
              logic.module.architectureId,
              capabilityTypeId,
            )
          : null
      }
      rows={logic.rows}
      slots={logic.slots}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      moduleFound={logic.module !== null}
      errors={logic.errors}
      onRetry={() => void store.getState().load()}
    />
  );
}

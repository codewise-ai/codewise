import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useCapabilityTypeLogic } from "../../hooks/useCapabilityTypeLogic";
import { CapabilityTypeTemplate } from "../templates/CapabilityTypeTemplate";

export function CapabilityTypePage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId, architectureId = "", capabilityTypeId = "" } = useParams();
  const ownerId = moduleId ?? architectureId;
  const logic = useCapabilityTypeLogic(store, ownerId, capabilityTypeId);

  return (
    <CapabilityTypeTemplate
      moduleId={ownerId}
      capabilityTypeId={capabilityTypeId}
      module={logic.module}
      capabilityType={logic.capabilityType}
      componentTypeOptions={logic.componentTypeOptions}
      slotDialog={logic.slotDialog}
      openCreateSlot={logic.openCreateSlot}
      openEditSlot={logic.openEditSlot}
      closeSlotDialog={logic.closeSlotDialog}
      saveSlot={logic.saveSlot}
      deleteSlot={logic.deleteSlot}
      savingSlot={logic.savingSlot}
      slotSaveError={logic.slotSaveError}
      previewSlot={logic.previewSlot}
      closeSlotPreview={logic.closeSlotPreview}
      slotPreviewTitle={logic.slotPreviewTitle}
      slotPreview={logic.slotPreview}
      slotPreviewLoading={logic.slotPreviewLoading}
      slotPreviewErrors={logic.slotPreviewErrors}
      updateCardinality={logic.updateCardinality}
      savingCardinality={logic.savingCardinality}
      cardinalitySaveError={logic.cardinalitySaveError}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

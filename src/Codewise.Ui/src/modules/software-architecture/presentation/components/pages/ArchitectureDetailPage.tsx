import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useArchitectureDetailLogic } from "../../hooks/useArchitectureDetailLogic";
import { ArchitectureDetailTemplate } from "../templates/ArchitectureDetailTemplate";

export interface ArchitectureDetailPageProps {
  store: StoreApi<ArchitectureDesignStore>;
}

export function ArchitectureDetailPage({ store }: ArchitectureDetailPageProps) {
  const { architectureId = "" } = useParams();
  const logic = useArchitectureDetailLogic(store, architectureId);

  return (
    <ArchitectureDetailTemplate
      architecture={logic.architecture}
      loading={logic.loading}
      errors={logic.errors}
      onRetry={logic.reload}
      creatingLayer={logic.creatingLayer}
      setCreatingLayer={logic.setCreatingLayer}
      editingLayer={logic.editingLayer}
      setEditingLayerId={logic.setEditingLayerId}
      removingLayer={logic.removingLayer}
      setRemovingLayerId={logic.setRemovingLayerId}
      renaming={logic.renaming}
      setRenaming={logic.setRenaming}
      renameError={logic.renameError}
      onRenameArchitecture={logic.renameArchitecture}
      saving={logic.saving}
      layerCreationError={logic.layerCreationError}
      layerSaveError={logic.layerSaveError}
      layerDeleteError={logic.layerDeleteError}
      onCreateLayer={logic.createLayer}
      onUpdateLayer={logic.updateLayer}
      onRemoveLayer={logic.removeLayer}
    />
  );
}

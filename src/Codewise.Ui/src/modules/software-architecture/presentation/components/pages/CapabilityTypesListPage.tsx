import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useCapabilityTypesListLogic } from "../../hooks/useCapabilityTypesListLogic";
import { CapabilityTypesListTemplate } from "../templates/CapabilityTypesListTemplate";

export function CapabilityTypesListPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId, architectureId } = useParams();
  const ownerId = moduleId ?? architectureId;
  const logic = useCapabilityTypesListLogic(store, ownerId);

  return (
    <CapabilityTypesListTemplate
      selectedModule={logic.selectedModule}
      modules={logic.modules}
      rows={logic.rows}
      query={logic.query}
      onQueryChange={logic.setQuery}
      onSwitchModule={logic.switchModule}
      openModuleHref={logic.openModuleHref}
      creating={logic.creating}
      setCreating={logic.setCreating}
      saving={logic.saving}
      creationError={logic.creationError}
      onCreateCapabilityType={logic.createCapabilityType}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

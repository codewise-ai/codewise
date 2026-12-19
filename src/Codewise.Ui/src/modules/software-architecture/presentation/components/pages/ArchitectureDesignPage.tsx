import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useArchitectureDesignLogic } from "../../hooks/useArchitectureDesignLogic";
import { ArchitectureDesignTemplate } from "../templates/ArchitectureDesignTemplate";

export interface ArchitectureDesignPageProps {
  store: StoreApi<ArchitectureDesignStore>;
}

export function ArchitectureDesignPage({ store }: ArchitectureDesignPageProps) {
  const logic = useArchitectureDesignLogic(store);

  return (
    <ArchitectureDesignTemplate
      model={logic.model}
      loading={logic.loading}
      errors={logic.errors}
      onRetry={logic.reload}
      creatingModule={logic.creatingModule}
      setCreatingModule={logic.setCreatingModule}
      savingModule={logic.savingModule}
      moduleCreationError={logic.moduleCreationError}
      architectures={logic.architectures}
      onCreateModule={logic.createModule}
    />
  );
}

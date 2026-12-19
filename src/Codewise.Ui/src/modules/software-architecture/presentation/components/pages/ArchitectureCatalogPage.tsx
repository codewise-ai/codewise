import { useState } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ApplicationError } from "@/common/model/types/error";
import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useArchitectureCatalogLogic } from "../../hooks/useArchitectureCatalogLogic";
import { ArchitectureCatalogTemplate } from "../templates/ArchitectureCatalogTemplate";

export interface ArchitectureCatalogPageProps {
  store: StoreApi<ArchitectureDesignStore>;
}

export function ArchitectureCatalogPage({ store }: ArchitectureCatalogPageProps) {
  const logic = useArchitectureCatalogLogic(store);
  const createArchitecture = useStore(store, (state) => state.createArchitecture);
  const creationErrors = useStore(
    store,
    (state) => state.creationErrors.architecture ?? null,
  );
  const [saving, setSaving] = useState(false);

  const onCreate = async (architectureId: string, name: string) => {
    setSaving(true);
    try {
      return await createArchitecture(architectureId, name);
    } finally {
      setSaving(false);
    }
  };

  return (
    <ArchitectureCatalogTemplate
      architectures={logic.architectures}
      loading={logic.loading}
      errors={logic.errors}
      onRetry={logic.reload}
      saving={saving}
      creationErrors={creationErrors satisfies ApplicationError[] | null}
      onCreate={onCreate}
    />
  );
}

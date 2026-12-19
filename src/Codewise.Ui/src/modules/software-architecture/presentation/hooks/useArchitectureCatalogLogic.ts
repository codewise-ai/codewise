import { useCallback, useEffect } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";

export function useArchitectureCatalogLogic(
  store: StoreApi<ArchitectureDesignStore>,
) {
  const architectures = useStore(store, (state) => state.architectures);
  const loading = useStore(store, (state) => state.architecturesLoading);
  const errors = useStore(store, (state) => state.architecturesErrors);
  const load = useStore(store, (state) => state.loadArchitectures);

  const reload = useCallback(() => {
    void load();
  }, [load]);

  useEffect(() => {
    if (architectures === null) {
      void load();
    }
  }, [architectures, load]);

  return { architectures, loading, errors, reload };
}

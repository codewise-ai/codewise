import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import type { CreateModuleRequest } from "../../application/model/vms/creation";

export function useArchitectureDesignLogic(
  store: StoreApi<ArchitectureDesignStore>,
) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [creatingModule, setCreatingModule] = useState(false);
  const [savingModule, setSavingModule] = useState(false);

  useEffect(() => {
    if (state.architectures === null) {
      void state.loadArchitectures();
    }
  }, [state.architectures, state.loadArchitectures]);

  const reload = useCallback(() => {
    void state.load();
  }, [state.load]);

  const createModule = useCallback(
    async (input: CreateModuleRequest) => {
      setSavingModule(true);
      try {
        const module = await store.getState().createModule(input);
        if (module) {
          setCreatingModule(false);
          navigate(`/system/${encodeURIComponent(module.moduleId)}`);
          return true;
        }

        return false;
      } finally {
        setSavingModule(false);
      }
    },
    [store, navigate],
  );

  return {
    model: state.model,
    loading: state.loading,
    errors: state.errors,
    modelLoaded: state.model !== null,
    reload,
    creatingModule,
    setCreatingModule,
    savingModule,
    moduleCreationError: state.creationErrors["module"] ?? null,
    createModule,
    architectures: state.architectures ?? [],
  };
}

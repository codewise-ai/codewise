import { useCallback, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import type { CreateLayerRequest } from "../../application/model/vms/creation";
import { layerHref } from "../utils/format";

export function useArchitectureModuleLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [creatingLayer, setCreatingLayer] = useState(false);
  const [savingLayer, setSavingLayer] = useState(false);

  const module = state.model?.modules.find((item) => item.id === moduleId) ?? null;

  const reload = useCallback(() => {
    void state.load();
  }, [state.load]);

  const createLayer = useCallback(
    async (input: CreateLayerRequest) => {
      setSavingLayer(true);
      try {
        const layer = await store.getState().createLayer(moduleId, input);
        if (layer) {
          setCreatingLayer(false);
          navigate(layerHref(module?.architectureId ?? moduleId, layer.layerId));
          return true;
        }

        return false;
      } finally {
        setSavingLayer(false);
      }
    },
    [store, moduleId, module?.architectureId, navigate],
  );

  const layerCreationError =
    state.creationErrors[`layer/${moduleId}`] ?? null;
  const bindingError = state.creationErrors[`binding/${moduleId}`] ?? null;

  const bindBoundary = useCallback(
    async (input: {
      bindingId: string;
      name: string;
      targetBoundaryId: string;
    }) => store.getState().bindBoundary(moduleId, input),
    [store, moduleId],
  );

  const unbindBoundary = useCallback(
    async (bindingId: string) =>
      store.getState().unbindBoundary(moduleId, bindingId),
    [store, moduleId],
  );

  const updateBoundaryBinding = useCallback(
    async (
      bindingId: string,
      input: {
        newBindingId: string;
        name: string;
        targetBoundaryId: string;
      },
    ) => store.getState().updateBoundaryBinding(moduleId, bindingId, input),
    [store, moduleId],
  );

  return {
    module,
    boundaries: module?.boundaries ?? [],
    catalogBoundaries: state.model?.boundaries ?? [],
    bindingError,
    bindBoundary,
    updateBoundaryBinding,
    unbindBoundary,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
    reload,
    creatingLayer,
    setCreatingLayer,
    savingLayer,
    layerCreationError,
    createLayer,
  };
}

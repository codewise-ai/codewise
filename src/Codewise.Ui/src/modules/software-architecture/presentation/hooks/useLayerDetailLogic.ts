import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  CreateComponentTypeFormInput,
  UpdateLayerRequest,
} from "../../application/model/vms/creation";
import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import { architectureAsModule } from "../../application/services/architecture-as-module";
import { componentTypeHref } from "../utils/format";

export type LayerTab = "general" | "specification" | "types";

export function useLayerDetailLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
  layerId: string,
) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [tab, setTab] = useState<LayerTab>("general");

  const { loadArchitectures, architectures } = state;

  useEffect(() => {
    if (architectures === null) {
      void loadArchitectures();
    }
  }, [architectures, loadArchitectures]);

  const ownerModule =
    state.model?.modules.find(
      (item) => item.id === moduleId || item.architectureId === moduleId,
    ) ?? null;
  const architecture =
    architectures?.find((entry) => entry.id === moduleId) ?? null;
  // The Architecture area has no module; the catalog entry carries the same structure.
  const module = ownerModule ?? (architecture ? architectureAsModule(architecture) : null);
  const architectureScoped = ownerModule === null && architecture !== null;
  const layer = module?.layers.find((item) => item.id === layerId) ?? null;

  const { loadSpecification } = state;

  useEffect(() => {
    setTab("general");
  }, [layerId]);

  useEffect(() => {
    if (tab === "specification" && layer?.key) {
      void loadSpecification(layer.key);
    }
  }, [tab, layer?.key, loadSpecification]);

  const specification = layer?.key
    ? state.specifications[layer.key]
    : undefined;
  const specificationLoading =
    layer?.key !== undefined && state.specificationLoadingKey === layer.key;
  const specificationError = layer?.key
    ? state.specificationErrors[layer.key] ?? null
    : null;

  const [savingSpecification, setSavingSpecification] = useState(false);
  const specificationSaveError = layer?.key
    ? state.specificationSaveErrors[layer.key] ?? null
    : null;

  const [creatingComponentType, setCreatingComponentType] = useState(false);
  const [savingComponentType, setSavingComponentType] = useState(false);

  const [editingLayer, setEditingLayer] = useState(false);
  const [savingLayer, setSavingLayer] = useState(false);
  const architectureId = module?.architectureId ?? moduleId;

  const createComponentType = useCallback(
    async (input: CreateComponentTypeFormInput) => {
      setSavingComponentType(true);
      try {
        const result = await store
          .getState()
          .createComponentType(moduleId, { ...input, layerId });
        if (result) {
          setCreatingComponentType(false);
          navigate(
            componentTypeHref(
              module?.architectureId ?? moduleId,
              layerId,
              result.componentTypeId,
            ),
          );
          return true;
        }

        return false;
      } finally {
        setSavingComponentType(false);
      }
    },
    [store, moduleId, layerId, module?.architectureId, navigate],
  );

  const componentTypeCreationError =
    state.creationErrors[`componentType/${moduleId}/${layerId}`] ?? null;

  const saveSpecification = useCallback(
    async (input: UpdateSpecificationRequest) => {
      if (!layer?.key) {
        return false;
      }

      setSavingSpecification(true);
      try {
        return await store.getState().saveSpecification(layer.key, {
          content: input.content,
        });
      } finally {
        setSavingSpecification(false);
      }
    },
    [layer?.key, store, state.specifications],
  );

  const saveLayer = useCallback(
    async (input: UpdateLayerRequest) => {
      setSavingLayer(true);
      try {
        const saved = await store
          .getState()
          .updateLayer(architectureId, layerId, input);
        if (saved) {
          setEditingLayer(false);
        }

        return saved;
      } finally {
        setSavingLayer(false);
      }
    },
    [store, architectureId, layerId],
  );

  const reload = useCallback(() => {
    void state.load();
    if (architectures !== null && architectureScoped) {
      void state.loadArchitectures();
    }
  }, [state.load, state.loadArchitectures, architectures, architectureScoped]);

  const reloadSpecification = useCallback(() => {
    if (layer?.key) {
      void loadSpecification(layer.key);
    }
  }, [layer?.key, loadSpecification]);

  const bottomLayers =
    module?.layers.filter(
      (candidate) =>
        candidate.id !== layerId &&
        candidate.kind?.toLowerCase() === "bottom",
    ) ?? [];

  return {
    module,
    layer,
    architecture,
    architectureScoped,
    bottomLayers,
    tab,
    setTab,
    specification,
    specificationLoading,
    specificationError,
    savingSpecification,
    specificationSaveError,
    saveSpecification,
    creatingComponentType,
    setCreatingComponentType,
    savingComponentType,
    componentTypeCreationError,
    createComponentType,
    editingLayer,
    setEditingLayer,
    savingLayer,
    layerSaveError:
      state.creationErrors[`layer/${architectureId}/${layerId}`] ?? null,
    saveLayer,
    loading: state.loading,
    modelLoaded: state.model !== null || architectureScoped,
    errors: state.errors,
    reload,
    reloadSpecification,
  };
}

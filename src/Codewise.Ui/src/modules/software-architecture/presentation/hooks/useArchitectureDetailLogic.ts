import { useCallback, useEffect, useState } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import type {
  CreateLayerRequest,
  UpdateLayerRequest,
  RenameArchitectureRequest,
} from "../../application/model/vms/creation";

/**
 * The Architecture page owns the definition: it creates, renames and removes the
 * layers of one standalone architecture without going through a module.
 */
export function useArchitectureDetailLogic(
  store: StoreApi<ArchitectureDesignStore>,
  architectureId: string,
) {
  const architectures = useStore(store, (state) => state.architectures);
  const loading = useStore(store, (state) => state.architecturesLoading);
  const errors = useStore(store, (state) => state.architecturesErrors);
  const loadArchitectures = useStore(store, (state) => state.loadArchitectures);
  const creationErrors = useStore(store, (state) => state.creationErrors);

  useEffect(() => {
    if (architectures === null) {
      void loadArchitectures();
    }
  }, [architectures, loadArchitectures]);

  const architecture =
    architectures?.find((entry) => entry.id === architectureId) ?? null;

  const [creatingLayer, setCreatingLayer] = useState(false);
  const [editingLayerId, setEditingLayerId] = useState<string | null>(null);
  const [removingLayerId, setRemovingLayerId] = useState<string | null>(null);
  const [renaming, setRenaming] = useState(false);
  const [saving, setSaving] = useState(false);

  const reload = useCallback(() => {
    void store.getState().loadArchitectures();
  }, [store]);

  const createLayer = useCallback(
    async (input: CreateLayerRequest) => {      setSaving(true);
      try {
        const created = await store.getState().createLayer(architectureId, input);
        if (created) {
          setCreatingLayer(false);
          return true;
        }

        return false;
      } finally {
        setSaving(false);
      }
    },
    [store, architectureId],
  );

  const renameArchitecture = useCallback(
    async (input: RenameArchitectureRequest) => {
      setSaving(true);
      try {
        const saved = await store
          .getState()
          .renameArchitecture(architectureId, input.name);
        if (saved) {
          setRenaming(false);
        }

        return saved;
      } finally {
        setSaving(false);
      }
    },
    [store, architectureId],
  );

  const updateLayer = useCallback(
    async (input: UpdateLayerRequest) => {
      if (!editingLayerId) {
        return false;
      }

      setSaving(true);
      try {
        const saved = await store
          .getState()
          .updateLayer(architectureId, editingLayerId, input);
        if (saved) {
          setEditingLayerId(null);
        }

        return saved;
      } finally {
        setSaving(false);
      }
    },
    [store, architectureId, editingLayerId],
  );

  const removeLayer = useCallback(async () => {
    if (!removingLayerId) {
      return false;
    }

    setSaving(true);
    try {
      const removed = await store
        .getState()
        .deleteLayer(architectureId, removingLayerId);
      if (removed) {
        setRemovingLayerId(null);
      }

      return removed;
    } finally {
      setSaving(false);
    }
  }, [store, architectureId, removingLayerId]);

  const editingLayer =
    architecture?.layers.find((layer) => layer.id === editingLayerId) ?? null;
  const removingLayer =
    architecture?.layers.find((layer) => layer.id === removingLayerId) ?? null;

  return {
    architecture,
    loading,
    errors,
    reload,
    creatingLayer,
    setCreatingLayer,
    editingLayer,
    setEditingLayerId,
    removingLayer,
    setRemovingLayerId,
    renaming,
    setRenaming,
    renameError: creationErrors[`architecture/${architectureId}`] ?? null,
    renameArchitecture,
    saving,
    layerCreationError: creationErrors[`layer/${architectureId}`] ?? null,
    layerSaveError: editingLayerId
      ? creationErrors[`layer/${architectureId}/${editingLayerId}`] ?? null
      : null,
    layerDeleteError: removingLayerId
      ? creationErrors[`layer/${architectureId}/${removingLayerId}`] ?? null
      : null,
    createLayer,
    updateLayer,
    removeLayer,
  };
}

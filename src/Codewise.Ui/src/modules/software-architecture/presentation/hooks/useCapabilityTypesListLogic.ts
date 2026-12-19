import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import type { CreateCapabilityTypeFormInput } from "../components/organisms/CreateCapabilityTypeDialog";
import {
  capabilityTypeHref,
  capabilityTypesListHref,
  moduleHref,
  slotFillStats,
} from "../utils/format";

export interface CapabilityTypeListRow {
  id: string;
  name: string;
  slots: number;
  slotsFilled: number;
  capabilities: number;
}

export function useCapabilityTypesListLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string | undefined,
) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
  const [creating, setCreating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [errorScope, setErrorScope] = useState<string | null>(null);

  const modules = state.model?.modules ?? [];
  const selectedModule =
    modules.find(
      (module) =>
        module.id === moduleId || module.architectureId === moduleId,
    ) ??
    modules[0] ??
    null;

  useEffect(() => {
    if (!moduleId && selectedModule) {
      navigate(capabilityTypesListHref(selectedModule.architectureId ?? selectedModule.id), { replace: true });
    }
  }, [moduleId, selectedModule, navigate]);

  const rows: CapabilityTypeListRow[] = useMemo(() => {
    if (!selectedModule) {
      return [];
    }

    const needle = query.trim().toLowerCase();

    return selectedModule.capabilityTypes
      .filter(
        (capabilityType) =>
          !needle ||
          capabilityType.name.toLowerCase().includes(needle) ||
          capabilityType.id.toLowerCase().includes(needle),
      )
      .map((capabilityType) => {
        const stats = slotFillStats(capabilityType);

        return {
          id: capabilityType.id,
          name: capabilityType.name,
          slots: stats.slots,
          slotsFilled: stats.filled,
          capabilities: capabilityType.capabilities.length,
        };
      });
  }, [selectedModule, query]);

  const createCapabilityType = useCallback(
    async (input: CreateCapabilityTypeFormInput) => {
      setSaving(true);
      setErrorScope(`capabilityType/${input.moduleId}`);
      try {
        const capabilityType = await store
          .getState()
          .createCapabilityType(input.moduleId, {
            capabilityTypeId: input.capabilityTypeId,
            name: input.name,
            cardinality: input.cardinality,
          });
        if (capabilityType) {
          setCreating(false);
          navigate(
            capabilityTypeHref(
              capabilityType.architectureId,
              capabilityType.capabilityTypeId,
            ),
          );
          return true;
        }

        return false;
      } finally {
        setSaving(false);
      }
    },
    [store, navigate],
  );

  const creationError = errorScope
    ? state.creationErrors[errorScope] ?? null
    : null;

  return {
    modules,
    selectedModule,
    rows,
    query,
    setQuery,
    switchModule: (nextModuleId: string) =>
      navigate(
        capabilityTypesListHref(
          modules.find((item) => item.id === nextModuleId)?.architectureId ??
            nextModuleId,
        ),
      ),
    openModuleHref: selectedModule ? moduleHref(selectedModule.id) : null,
    creating,
    setCreating,
    saving,
    creationError,
    createCapabilityType,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

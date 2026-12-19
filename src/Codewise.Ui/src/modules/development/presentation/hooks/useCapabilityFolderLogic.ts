import { useMemo } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import {
  buildCapabilityTree,
  findDevelopmentModule,
  findModuleCapability,
} from "../../application/services/development-model";

export function useCapabilityFolderLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
  capabilityTypeId: string,
  capabilityId: string,
) {
  const state = useStore(store);
  const module = useMemo(
    () => findDevelopmentModule(state.model, moduleId),
    [state.model, moduleId],
  );
  const found = useMemo(() => {
    if (!module || !state.model) {
      return null;
    }
    return findModuleCapability(
      module,
      state.model.boundaries,
      capabilityTypeId,
      capabilityId,
    );
  }, [module, state.model, capabilityTypeId, capabilityId]);

  const rows = useMemo(
    () => (found ? buildCapabilityTree(found.item.components) : []),
    [found],
  );
  const slots = useMemo(
    () =>
      found
        ? [...new Set(found.item.components.map((component) => component.slotId))]
        : [],
    [found],
  );

  return {
    module,
    capability: found?.item ?? null,
    capabilityType: found?.capabilityType ?? null,
    rows,
    slots,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

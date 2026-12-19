import { useMemo, useState } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type {
  CapabilitySlotDto,
  CapabilityDto,
} from "../../application/model/dtos/architecture-design";
import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import type { CapabilityFormInput } from "../../application/model/vms/capability";
import type { CapabilityCardinality } from "../../application/model/vms/creation";
import type { ComponentOption } from "../../application/model/vms/capability";
import type {
  CreateCapabilitySlotRequest,
  ComponentTypeOption,
  SlotPreviewInput,
} from "../../application/model/vms/slot";

export type CapabilityDialogState =
  | { mode: "create" }
  | { mode: "edit"; capability: CapabilityDto }
  | null;

export type SlotDialogState =
  | { mode: "create" }
  | { mode: "edit"; slot: CapabilitySlotDto }
  | null;

export function useCapabilityTypeLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
  capabilityTypeId: string,
) {
  const state = useStore(store);
  const [capabilityDialog, setCapabilityDialog] =
    useState<CapabilityDialogState>(null);
  const [savingCapability, setSavingCapability] = useState(false);
  const [slotDialog, setSlotDialog] = useState<SlotDialogState>(null);
  const [savingSlot, setSavingSlot] = useState(false);
  const [savingCardinality, setSavingCardinality] = useState(false);
  const [previewTitle, setPreviewTitle] = useState<string | null>(null);

  const module =
    state.model?.modules.find(
      (item) => item.id === moduleId || item.architectureId === moduleId,
    ) ?? null;
  const capabilityType =
    module?.capabilityTypes.find((item) => item.id === capabilityTypeId) ?? null;

  // Every component of the module, with its component type key, layer and
  // boundary, so the dialog can restrict components to each slot's required type.
  const componentOptions = useMemo<ComponentOption[]>(() => {
    if (!module) {
      return [];
    }

    return module.layers.flatMap((layer) =>
      layer.componentTypes.flatMap((componentType) =>
        componentType.components.map((component) => ({
          id: component.id,
          name: component.name,
          layerId: layer.id,
          layerName: layer.name,
          boundaryId: component.boundaryBinding?.id ?? component.boundary.id,
          boundaryName:
            component.boundaryBinding?.name ?? component.boundary.name,
          componentTypeId: componentType.id,
          componentTypeKey: componentType.key ?? null,
          componentTypeName: componentType.name,
        })),
      ),
    );
  }, [module]);

  // Component types of the module, used to pick which type a slot requires.
  const componentTypeOptions = useMemo<ComponentTypeOption[]>(() => {
    if (!module) {
      return [];
    }

    return module.layers.flatMap((layer) =>
      layer.componentTypes
        .filter((componentType) => Boolean(componentType.key))
        .map((componentType) => ({
          key: componentType.key as string,
          id: componentType.id,
          name: componentType.name,
          layerId: layer.id,
          layerName: layer.name,
          placeholders: componentType.placeholders,
        })),
    );
  }, [module]);

  const saveCapability = async (input: CapabilityFormInput) => {
    if (!module || !capabilityType) {
      return false;
    }

    const components = input.components
      .filter((component) => component.componentId.length > 0)
      .map((component) => {
        const slot = capabilityType.slots.find(
          (item) => item.id === component.slotId,
        );
        const requiredTypeKey = slot?.componentType.key ?? null;
        const option =
          componentOptions.find(
            (candidate) =>
              candidate.id === component.componentId &&
              (!requiredTypeKey ||
                candidate.componentTypeKey === requiredTypeKey),
          ) ??
          componentOptions.find(
            (candidate) => candidate.id === component.componentId,
          ) ??
          null;

        return {
          slotId: component.slotId,
          componentId: component.componentId,
          layerId: option?.layerId ?? slot?.componentType.key?.split("/")[1] ?? "",
          boundaryId: option?.boundaryId ?? "",
        };
      });

    setSavingCapability(true);
    try {
      const saved = await store.getState().updateCapability(
        module.id,
        capabilityType.id,
        input.capabilityId,
        {
          name: input.name,
          components,
        },
      );
      if (saved) {
        setCapabilityDialog(null);
      }

      return saved;
    } finally {
      setSavingCapability(false);
    }
  };

  const saveSlot = async (input: CreateCapabilitySlotRequest) => {
    if (!module || !capabilityType) {
      return false;
    }

    setSavingSlot(true);
    try {
      const saved =
        slotDialog?.mode === "edit"
          ? await store.getState().updateCapabilitySlot(
              module.id,
              capabilityType.id,
              slotDialog.slot.id,
              {
                optional: input.optional,
                componentTypeKey: input.componentTypeKey,
                placeholderValues: input.placeholderValues,
              },
            )
          : (await store.getState().createCapabilitySlot(
              module.id,
              capabilityType.id,
              {
                slotId: input.slotId,
                optional: input.optional,
                componentTypeKey: input.componentTypeKey,
                placeholderValues: input.placeholderValues,
              },
            )) !== null;
      if (saved) {
        setSlotDialog(null);
      }

      return saved;
    } finally {
      setSavingSlot(false);
    }
  };

  const deleteSlot = async (slotId: string) => {
    if (!module || !capabilityType) {
      return false;
    }

    setSavingSlot(true);
    try {
      return await store
        .getState()
        .deleteCapabilitySlot(module.id, capabilityType.id, slotId);
    } finally {
      setSavingSlot(false);
    }
  };

  const previewSlot = async (input: SlotPreviewInput) => {
    if (!module) {
      return;
    }

    setPreviewTitle(input.componentTypeName);
    await store.getState().previewSlotComponent(
      module.architectureId ?? module.id,
      input.layerId,
      input.componentTypeId,
      {
        moduleId: module.id,
        componentId: input.componentId,
        componentName: input.componentName,
        placeholderValues: input.placeholderValues,
      },
    );
  };

  const closeSlotPreview = () => {
    setPreviewTitle(null);
    store.getState().clearSlotPreview();
  };

  const updateCardinality = async (cardinality: CapabilityCardinality) => {
    if (!module || !capabilityType) {
      return false;
    }

    setSavingCardinality(true);
    try {
      return await store.getState().updateCapabilityType(
        module.id,
        capabilityType.id,
        { name: capabilityType.name, cardinality },
      );
    } finally {
      setSavingCardinality(false);
    }
  };

  const capabilitySaveError = capabilityType
    ? state.capabilitySaveErrors[`${moduleId}/${capabilityType.id}`] ?? null
    : null;
  const slotSaveError = capabilityType
    ? state.slotSaveErrors[`${moduleId}/${capabilityType.id}`] ?? null
    : null;
  const cardinalitySaveError = capabilityType
    ? state.creationErrors[
        `capabilityType/${moduleId}/${capabilityType.id}`
      ] ?? null
    : null;

  return {
    module,
    capabilityType,
    componentOptions,
    componentTypeOptions,
    capabilityDialog,
    openCreateCapability: () => setCapabilityDialog({ mode: "create" }),
    openEditCapability: (capability: CapabilityDto) =>
      setCapabilityDialog({ mode: "edit", capability }),
    closeCapabilityDialog: () => setCapabilityDialog(null),
    saveCapability,
    savingCapability,
    capabilitySaveError,
    slotDialog,
    openCreateSlot: () => setSlotDialog({ mode: "create" }),
    openEditSlot: (slot: CapabilitySlotDto) =>
      setSlotDialog({ mode: "edit", slot }),
    closeSlotDialog: () => setSlotDialog(null),
    saveSlot,
    deleteSlot,
    savingSlot,
    slotSaveError,
    previewSlot,
    closeSlotPreview,
    slotPreviewTitle: previewTitle,
    slotPreview: state.slotPreview,
    slotPreviewLoading: state.slotPreviewLoading,
    slotPreviewErrors: state.slotPreviewErrors,
    updateCardinality,
    savingCardinality,
    cardinalitySaveError,
    loading: state.loading,
    modelLoaded: state.model !== null,
    errors: state.errors,
  };
}

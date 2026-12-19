import { useCallback, useEffect, useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import {
  componentTypeCacheId,
  type ArchitectureDesignStore,
  type ComponentTypeDetailsDto,
  type ModuleDto,
} from "@/modules/software-architecture";
import type { ApplicationError } from "@/common/model/types/error";
import type { DevelopmentStore } from "../../application/stores/development-logic";
import {
  componentCacheId,
  placeholderCacheId,
} from "../../application/services/cache-ids";
import type { PlaceholderValueDto } from "../../application/model/dtos/development";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import {
  UpdateComponentSchema,
  type UpdateComponentRequest,
} from "../../application/model/vms/component";

export type ComponentTab =
  | "general"
  | "specification"
  | "source"
  | "placeholders";

export interface ComponentLocation {
  module: ModuleDto;
  layerId: string;
  layerName: string;
  componentTypeId: string;
  componentTypeName: string;
  componentId: string;
  componentName: string;
  componentKey: string | null;
  boundaryId: string;
  boundaryName: string;
}

export interface PlaceholderState {
  value: PlaceholderValueDto | null;
  loading: boolean;
  error: ApplicationError[] | null;
  saveError: ApplicationError[] | null;
}

export function useComponentDetailLogic(
  architectureStore: StoreApi<ArchitectureDesignStore>,
  developmentStore: StoreApi<DevelopmentStore>,
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  componentId: string,
) {
  const modelState = useStore(architectureStore);
  const developmentState = useStore(developmentStore);
  const [tab, setTab] = useState<ComponentTab>("general");
  const [editing, setEditing] = useState(false);

  const location = useMemo<ComponentLocation | null>(() => {
    const module = modelState.model?.modules.find(
      (item) => item.id === moduleId,
    );
    const layer = module?.layers.find((item) => item.id === layerId);
    const componentType = layer?.componentTypes.find(
      (item) => item.id === componentTypeId,
    );
    const component = componentType?.components.find(
      (item) => item.id === componentId,
    );
    if (!module || !layer || !componentType || !component) {
      return null;
    }

    return {
      module,
      layerId: layer.id,
      layerName: layer.name,
      componentTypeId: componentType.id,
      componentTypeName: componentType.name,
      componentId: component.id,
      componentName: component.name,
      componentKey: component.key ?? null,
      boundaryId: component.boundaryBinding?.id ?? component.boundary.id,
      boundaryName:
        component.boundaryBinding?.name ?? component.boundary.name,
    };
  }, [modelState.model, moduleId, layerId, componentTypeId, componentId]);

  const detailsId = componentCacheId(moduleId, layerId, componentTypeId, componentId);
  const details = developmentState.componentDetails[detailsId];
  const detailsLoading =
    developmentState.componentDetailsLoading[detailsId] === true;
  const detailsError =
    developmentState.componentDetailsErrors[detailsId] ?? null;
  const saveError = developmentState.componentSaveErrors[detailsId] ?? null;

  useEffect(() => {
    setTab("general");
    setEditing(false);
  }, [componentId]);

  useEffect(() => {
    if (
      location &&
      !(detailsId in developmentState.componentDetails)
    ) {
      void developmentStore
        .getState()
        .loadComponent(
          location.module.id,
          location.layerId,
          location.componentTypeId,
          location.componentId,
        );
    }
  }, [location, detailsId, developmentState.componentDetails, developmentStore]);

  // The declared placeholders belong to the component type; read them through the
  // shared architecture store so both stages see the same cache.
  const typeCacheKey = location
    ? componentTypeCacheId(
        location.module.id,
        location.layerId,
        location.componentTypeId,
      )
    : "";
  const componentTypeDetails: ComponentTypeDetailsDto | null = location
    ? modelState.componentTypeDetails[typeCacheKey] ?? null
    : null;
  const componentTypeLoading =
    modelState.componentTypeDetailsLoadingKey === typeCacheKey;
  const componentTypeError = location
    ? modelState.componentTypeDetailsErrors[typeCacheKey] ?? null
    : null;

  useEffect(() => {
    if (
      location &&
      !(typeCacheKey in modelState.componentTypeDetails)
    ) {
      void architectureStore
        .getState()
        .loadComponentTypeDetails(
          location.module.id,
          location.layerId,
          location.componentTypeId,
        );
    }
  }, [
    location,
    typeCacheKey,
    modelState.componentTypeDetails,
    architectureStore,
  ]);

  const effectivePlaceholders =
    componentTypeDetails?.effectivePlaceholders ?? [];

  // Placeholder content is read one value at a time so a stale value only
  // blocks its own card, never the whole tab.
  useEffect(() => {
    if (tab !== "placeholders" || effectivePlaceholders.length === 0) {
      return;
    }

    for (const placeholder of effectivePlaceholders) {
      const key = placeholderCacheId(
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholder.id,
      );
      if (!(key in developmentState.placeholderValues)) {
        void developmentStore
          .getState()
          .loadPlaceholderValue(
            moduleId,
            layerId,
            componentTypeId,
            componentId,
            placeholder.id,
          );
      }
    }
  }, [
    tab,
    effectivePlaceholders,
    moduleId,
    layerId,
    componentTypeId,
    componentId,
    developmentState.placeholderValues,
    developmentStore,
  ]);

  const specification = location?.componentKey
    ? modelState.specifications[location.componentKey]
    : undefined;
  const specificationLoading =
    location?.componentKey !== undefined &&
    modelState.specificationLoadingKey === location.componentKey;
  const specificationError = location?.componentKey
    ? modelState.specificationErrors[location.componentKey] ?? null
    : null;
  const specificationSaveError = location?.componentKey
    ? modelState.specificationSaveErrors[location.componentKey] ?? null
    : null;

  useEffect(() => {
    if (tab === "specification" && location?.componentKey) {
      void architectureStore
        .getState()
        .loadSpecification(location.componentKey);
    }
  }, [tab, location?.componentKey, architectureStore]);

  const [savingGeneral, setSavingGeneral] = useState(false);
  const [savingSpecification, setSavingSpecification] = useState(false);
  const [savingPlaceholderId, setSavingPlaceholderId] = useState<string | null>(
    null,
  );

  const generalForm = useForm<UpdateComponentRequest>({
    resolver: zodResolver(UpdateComponentSchema),
    mode: "onChange",
    values: details
      ? { name: details.name, boundaryBindingId: details.boundaryId }
      : undefined,
  });

  const onGeneralSubmit = generalForm.handleSubmit(async (input) => {
    if (!location) {
      return;
    }

    setSavingGeneral(true);
    try {
      const saved = await developmentStore
        .getState()
        .updateComponent(
          location.module.id,
          location.layerId,
          location.componentTypeId,
          location.componentId,
          input,
        );
      if (saved) {
        setEditing(false);
        // The catalog, breadcrumbs and boundary counts live in the model cache.
        void architectureStore.getState().load();
      }
    } finally {
      setSavingGeneral(false);
    }
  });

  const saveSpecification = useCallback(
    async (input: UpdateSpecificationRequest) => {
      if (!location?.componentKey) {
        return false;
      }

      setSavingSpecification(true);
      try {
        return await architectureStore.getState().saveSpecification(
          location.componentKey,
          {
            content: input.content,
          },
        );
      } finally {
        setSavingSpecification(false);
      }
    },
    [location?.componentKey, architectureStore, modelState.specifications],
  );

  const placeholderStates = useMemo<
    Record<string, PlaceholderState>
  >(() => {
    const states: Record<string, PlaceholderState> = {};

    for (const placeholder of effectivePlaceholders) {
      const key = placeholderCacheId(
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholder.id,
      );
      states[placeholder.id] = {
        value: developmentState.placeholderValues[key] ?? null,
        loading: developmentState.placeholderLoading[key] === true,
        error: developmentState.placeholderErrors[key] ?? null,
        saveError: developmentState.placeholderSaveErrors[key] ?? null,
      };
    }

    return states;
  }, [
    effectivePlaceholders,
    moduleId,
    layerId,
    componentTypeId,
    componentId,
    developmentState.placeholderValues,
    developmentState.placeholderLoading,
    developmentState.placeholderErrors,
    developmentState.placeholderSaveErrors,
  ]);

  const savePlaceholder = useCallback(
    async (placeholderId: string, content: string) => {
      setSavingPlaceholderId(placeholderId);
      try {
        const key = placeholderCacheId(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
        return await developmentStore.getState().savePlaceholderValue(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
          {
            content,
            expectedSha256:
              developmentState.placeholderValues[key]?.sha256 ?? null,
          },
        );
      } finally {
        setSavingPlaceholderId(null);
      }
    },
    [
      moduleId,
      layerId,
      componentTypeId,
      componentId,
      developmentStore,
      developmentState.placeholderValues,
    ],
  );

  const reloadPlaceholder = useCallback(
    async (placeholderId: string) => {
      await developmentStore
        .getState()
        .reloadPlaceholderValue(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
    },
    [moduleId, layerId, componentTypeId, componentId, developmentStore],
  );

  const capabilities = useMemo(() => {
    if (!location) {
      return [];
    }

    return location.module.capabilityTypes.flatMap((capabilityType) =>
      capabilityType.capabilities.flatMap((capability) =>
        capability.components
          .filter((component) =>
            location.componentKey && component.component.key
              ? component.component.key === location.componentKey
              : component.componentId === componentId,
          )
          .map((component) => ({
            id: `${capability.id}:${component.slotId}`,
            name: capability.name,
            slotId: component.slotId,
            capabilityTypeId: capabilityType.id,
            capabilityTypeName: capabilityType.name,
          })),
      ),
    );
  }, [location, componentId]);

  return {
    module: location?.module ?? null,
    layerId: location?.layerId ?? "",
    layerName: location?.layerName ?? "",
    componentTypeId: location?.componentTypeId ?? "",
    componentTypeName: location?.componentTypeName ?? "",
    componentId: location?.componentId ?? "",
    componentName: location?.componentName ?? "",
    componentKey: location?.componentKey ?? null,
    boundaryId: location?.boundaryId ?? "",
    boundaryName: location?.boundaryName ?? "",
    componentTypeDetails,
    componentTypeLoading,
    componentTypeError,
    details,
    detailsLoading,
    detailsError,
    saveError,
    boundaries: location?.module.boundaries ?? [],
    capabilities,
    specification,
    specificationLoading,
    specificationError,
    specificationSaveError,
    savingSpecification,
    saveSpecification,
    generalForm: {
      register: generalForm.register,
      errors: generalForm.formState.errors,
    },
    onGeneralSubmit,
    savingGeneral,
    editing,
    setEditing,
    effectivePlaceholders,
    placeholderStates,
    savePlaceholder,
    reloadPlaceholder,
    savingPlaceholderId,
    tab,
    setTab,
    loading: modelState.loading,
    modelLoaded: modelState.model !== null,
    errors: modelState.errors,
  };
}

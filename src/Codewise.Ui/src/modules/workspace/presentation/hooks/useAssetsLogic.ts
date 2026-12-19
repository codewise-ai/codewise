import { useCallback, useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import {
  componentTypeCacheId,
  type ArchitectureDesignStore,
  type ComponentDto,
  type ComponentTypeDto,
} from "@/modules/software-architecture";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  ComponentTypeDetailsDto,
  TemplateAssetDto,
} from "@/modules/software-architecture";

export type AssetTab =
  | "specification"
  | "path-template"
  | "content-template"
  | "sample"
  | "placeholder-values";

export interface AssetItem {
  id: string;
  kind: "component-type" | "component";
  label: string;
  group: string;
  moduleId?: string;
  layerId?: string;
  componentTypeId?: string;
  componentId?: string;
  openHref: string;
}

export function useAssetsLogic(
  architectureStore: StoreApi<ArchitectureDesignStore>,
) {
  const modelState = useStore(architectureStore);
  const [searchParams, setSearchParams] = useSearchParams();
  const [tab, setTab] = useState<AssetTab>("specification");

  const items = useMemo<AssetItem[]>(() => {
    const options: AssetItem[] = [];

    for (const module of modelState.model?.modules ?? []) {
      for (const layer of module.layers) {
        for (const componentType of layer.componentTypes) {
          options.push({
            id: `component-type:${module.id}/${layer.id}/${componentType.id}`,
            kind: "component-type",
            label: `${module.name} / ${layer.name} / ${componentType.name}`,
            group: "Component types",
            moduleId: module.id,
            layerId: layer.id,
            componentTypeId: componentType.id,
            openHref: `/system/${encodeURIComponent(
              module.id,
            )}/layers/${encodeURIComponent(
              layer.id,
            )}/types/${encodeURIComponent(componentType.id)}`,
          });

          for (const component of componentType.components) {
            options.push({
              id: `component:${module.id}/${component.id}`,
              kind: "component",
              label: `${module.name} / ${layer.name} / ${component.name}`,
              group: "Components",
              moduleId: module.id,
              layerId: layer.id,
              componentTypeId: componentType.id,
              componentId: component.id,
              openHref: `/development/${encodeURIComponent(
                module.id,
              )}/${encodeURIComponent(component.id)}`,
            });
          }
        }
      }
    }

    return options;
  }, [modelState.model]);

  const selected =
    items.find((item) => item.id === searchParams.get("item")) ??
    items[0] ??
    null;
  const selectedId = selected?.id ?? "";

  useEffect(() => {
    setTab("specification");
  }, [selectedId]);

  const componentType = useMemo<ComponentTypeDto | null>(() => {
    if (selected?.kind !== "component-type" || !modelState.model) {
      return null;
    }

    const module = modelState.model.modules.find(
      (item) => item.id === selected.moduleId,
    );
    const layer = module?.layers.find((item) => item.id === selected.layerId);
    return (
      layer?.componentTypes.find(
        (item) => item.id === selected.componentTypeId,
      ) ?? null
    );
  }, [selected, modelState.model]);

  const component = useMemo<ComponentDto | null>(() => {
    if (selected?.kind !== "component" || !modelState.model) {
      return null;
    }

    const module = modelState.model.modules.find(
      (item) => item.id === selected.moduleId,
    );
    const layer = module?.layers.find((item) => item.id === selected.layerId);
    const componentType = layer?.componentTypes.find(
      (item) => item.id === selected.componentTypeId,
    );
    return (
      componentType?.components.find(
        (item) => item.id === selected.componentId,
      ) ?? null
    );
  }, [selected, modelState.model]);

  const cacheId =
    selected?.kind === "component-type"
      ? componentTypeCacheId(
          selected.moduleId ?? "",
          selected.layerId ?? "",
          selected.componentTypeId ?? "",
        )
      : "";

  useEffect(() => {
    if (
      selected?.kind === "component-type" &&
      cacheId &&
      !(cacheId in modelState.componentTypeDetails)
    ) {
      void architectureStore
        .getState()
        .loadComponentTypeDetails(
          selected.moduleId ?? "",
          selected.layerId ?? "",
          selected.componentTypeId ?? "",
        );
    }
  }, [
    selected,
    cacheId,
    modelState.componentTypeDetails,
    architectureStore,
  ]);

  useEffect(() => {
    if (selected?.kind !== "component-type" || !cacheId) {
      return;
    }

    if (!(cacheId in modelState.pathTemplates)) {
      void architectureStore
        .getState()
        .loadPathTemplate(
          selected.moduleId ?? "",
          selected.layerId ?? "",
          selected.componentTypeId ?? "",
        );
    }
    if (!(cacheId in modelState.contentTemplates)) {
      void architectureStore
        .getState()
        .loadContentTemplate(
          selected.moduleId ?? "",
          selected.layerId ?? "",
          selected.componentTypeId ?? "",
        );
    }
    if (!(cacheId in modelState.samples)) {
      void architectureStore
        .getState()
        .loadSample(
          selected.moduleId ?? "",
          selected.layerId ?? "",
          selected.componentTypeId ?? "",
        );
    }
  }, [
    selected,
    cacheId,
    modelState.pathTemplates,
    modelState.contentTemplates,
    modelState.samples,
    architectureStore,
  ]);

  const specificationKey = componentType?.key ?? component?.key ?? null;

  useEffect(() => {
    if (
      specificationKey &&
      !(specificationKey in modelState.specifications)
    ) {
      void architectureStore.getState().loadSpecification(specificationKey);
    }
  }, [
    specificationKey,
    modelState.specifications,
    architectureStore,
  ]);

  const [savingSpecification, setSavingSpecification] = useState(false);
  const saveSpecification = useCallback(
    async (input: UpdateSpecificationRequest) => {
      if (!specificationKey) {
        return false;
      }

      setSavingSpecification(true);
      try {
        return await architectureStore.getState().saveSpecification(
          specificationKey,
          {
            content: input.content,
          },
        );
      } finally {
        setSavingSpecification(false);
      }
    },
    [specificationKey, architectureStore, modelState.specifications],
  );

  const details: ComponentTypeDetailsDto | null = cacheId
    ? modelState.componentTypeDetails[cacheId] ?? null
    : null;
  const pathTemplate: TemplateAssetDto | null = cacheId
    ? modelState.pathTemplates[cacheId] ?? null
    : null;
  const contentTemplate: TemplateAssetDto | null = cacheId
    ? modelState.contentTemplates[cacheId] ?? null
    : null;
  const sample: TemplateAssetDto | null = cacheId
    ? modelState.samples[cacheId] ?? null
    : null;

  const selectItem = (id: string) => {
    const params = new URLSearchParams(searchParams);
    params.set("item", id);
    setSearchParams(params, { replace: true });
  };

  return {
    items,
    selected,
    selectedId,
    selectItem,
    tab,
    setTab,
    specification: specificationKey
      ? modelState.specifications[specificationKey]
      : undefined,
    specificationLoading:
      specificationKey !== null &&
      modelState.specificationLoadingKey === specificationKey,
    specificationError: specificationKey
      ? modelState.specificationErrors[specificationKey] ?? null
      : null,
    specificationSaveError: specificationKey
      ? modelState.specificationSaveErrors[specificationKey] ?? null
      : null,
    savingSpecification,
    saveSpecification,
    details,
    component,
    pathTemplate,
    contentTemplate,
    sample,
    templatesLoading: cacheId !== "" && modelState.templatesLoadingKey === cacheId,
    templateError: cacheId ? modelState.templateErrors[cacheId] ?? null : null,
    sampleLoading: cacheId !== "" && modelState.sampleLoadingKey === cacheId,
    sampleError: cacheId ? modelState.sampleErrors[cacheId] ?? null : null,
    loading: modelState.loading,
    modelLoaded: modelState.model !== null,
    errors: modelState.errors,
  };
}

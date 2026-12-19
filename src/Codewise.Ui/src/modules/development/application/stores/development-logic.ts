import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { DevelopmentApis } from "../abstractions/api/development-apis";
import type {
  ComponentDetailsDto,
  PlaceholderValueDto,
} from "../model/dtos/development";
import type { UpdateComponentRequest } from "../model/vms/component";
import type { UpdatePlaceholderValueRequest } from "../model/vms/placeholder-value";
import { componentCacheId, placeholderCacheId } from "../services/cache-ids";

export interface DevelopmentStore {
  componentDetails: Record<string, ComponentDetailsDto | null>;
  componentDetailsLoading: Record<string, boolean>;
  componentDetailsErrors: Record<string, ApplicationError[]>;
  componentSaveErrors: Record<string, ApplicationError[]>;

  placeholderValues: Record<string, PlaceholderValueDto>;
  placeholderLoading: Record<string, boolean>;
  placeholderErrors: Record<string, ApplicationError[]>;
  placeholderSaveErrors: Record<string, ApplicationError[]>;

  loadComponent: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ) => Promise<void>;
  reloadComponent: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ) => Promise<void>;
  updateComponent: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    input: UpdateComponentRequest,
  ) => Promise<boolean>;

  loadPlaceholderValue: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ) => Promise<void>;
  reloadPlaceholderValue: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ) => Promise<void>;
  savePlaceholderValue: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
    update: UpdatePlaceholderValueRequest,
  ) => Promise<boolean>;

  clearErrors: () => void;
}

export function createDevelopmentStore(
  apis: DevelopmentApis,
): StoreApi<DevelopmentStore> {
  return createStore<DevelopmentStore>((set, get) => {
    const readComponent = async (
      moduleId: string,
      layerId: string,
      componentTypeId: string,
      componentId: string,
    ) => {
      const id = componentCacheId(moduleId, layerId, componentTypeId, componentId);
      set((state) => ({
        componentDetailsLoading: {
          ...state.componentDetailsLoading,
          [id]: true,
        },
        componentDetailsErrors: dropKey(state.componentDetailsErrors, id),
      }));

      try {
        const details = await apis.getComponent(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
        );
        set((state) => ({
          componentDetails: { ...state.componentDetails, [id]: details },
          componentDetailsLoading: dropKey(state.componentDetailsLoading, id),
        }));
      } catch (error) {
        set((state) => ({
          componentDetailsErrors: {
            ...state.componentDetailsErrors,
            [id]: toApplicationErrors(error),
          },
          componentDetailsLoading: dropKey(state.componentDetailsLoading, id),
        }));
      }
    };

    const readPlaceholderValue = async (
      moduleId: string,
      layerId: string,
      componentTypeId: string,
      componentId: string,
      placeholderId: string,
    ) => {
      const id = placeholderCacheId(
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
      );
      set((state) => ({
        placeholderLoading: { ...state.placeholderLoading, [id]: true },
        placeholderErrors: dropKey(state.placeholderErrors, id),
      }));

      try {
        const value = await apis.getPlaceholderValue(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
        set((state) => ({
          placeholderValues: { ...state.placeholderValues, [id]: value },
          placeholderLoading: dropKey(state.placeholderLoading, id),
        }));
      } catch (error) {
        set((state) => ({
          placeholderErrors: {
            ...state.placeholderErrors,
            [id]: toApplicationErrors(error),
          },
          placeholderLoading: dropKey(state.placeholderLoading, id),
        }));
      }
    };

    return {
      componentDetails: {},
      componentDetailsLoading: {},
      componentDetailsErrors: {},
      componentSaveErrors: {},

      placeholderValues: {},
      placeholderLoading: {},
      placeholderErrors: {},
      placeholderSaveErrors: {},

      loadComponent: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
      ) => {
        const id = componentCacheId(moduleId, layerId, componentTypeId, componentId);
        if (id in get().componentDetails) {
          return;
        }

        await readComponent(moduleId, layerId, componentTypeId, componentId);
      },

      reloadComponent: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
      ) => {
        await readComponent(moduleId, layerId, componentTypeId, componentId);
      },

      updateComponent: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        input,
      ) => {
        const id = componentCacheId(moduleId, layerId, componentTypeId, componentId);
        set((state) => ({
          componentSaveErrors: dropKey(state.componentSaveErrors, id),
        }));

        try {
          const details = await apis.updateComponent(
            moduleId,
            layerId,
            componentTypeId,
            componentId,
            input,
          );
          set((state) => ({
            componentDetails: {
              ...state.componentDetails,
              [id]: details,
            },
          }));
          return true;
        } catch (error) {
          set((state) => ({
            componentSaveErrors: {
              ...state.componentSaveErrors,
              [id]: toApplicationErrors(error),
            },
          }));
          return false;
        }
      },

      loadPlaceholderValue: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
      ) => {
        const id = placeholderCacheId(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
        if (id in get().placeholderValues) {
          return;
        }

        await readPlaceholderValue(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
      },

      reloadPlaceholderValue: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
      ) => {
        await readPlaceholderValue(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
      },

      savePlaceholderValue: async (
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
        update,
      ) => {
        const id = placeholderCacheId(
          moduleId,
          layerId,
          componentTypeId,
          componentId,
          placeholderId,
        );
        set((state) => ({
          placeholderSaveErrors: dropKey(state.placeholderSaveErrors, id),
        }));

        try {
          const value = await apis.setPlaceholderValue(
            moduleId,
            layerId,
            componentTypeId,
            componentId,
            placeholderId,
            update,
          );
          set((state) => {
            const componentIdKey = componentCacheId(
              moduleId,
              layerId,
              componentTypeId,
              componentId,
            );
            const details = state.componentDetails[componentIdKey];

            return {
              placeholderValues: {
                ...state.placeholderValues,
                [id]: value,
              },
              componentDetails: details
                ? {
                    ...state.componentDetails,
                    [componentIdKey]: {
                      ...details,
                      placeholderValues: [
                        ...details.placeholderValues.filter(
                          (item) => item.id !== value.placeholderId,
                        ),
                        ...(value.sha256
                          ? [{ id: value.placeholderId, sha256: value.sha256 }]
                          : []),
                      ],
                    },
                  }
                : state.componentDetails,
            };
          });
          return true;
        } catch (error) {
          set((state) => ({
            placeholderSaveErrors: {
              ...state.placeholderSaveErrors,
              [id]: toApplicationErrors(error),
            },
          }));
          return false;
        }
      },

      clearErrors: () =>
        set({
          componentDetailsErrors: {},
          componentSaveErrors: {},
          placeholderErrors: {},
          placeholderSaveErrors: {},
        }),
    };
  });
}

function dropKey<T>(record: Record<string, T>, key: string): Record<string, T> {
  if (!(key in record)) {
    return record;
  }

  const next = { ...record };
  delete next[key];
  return next;
}

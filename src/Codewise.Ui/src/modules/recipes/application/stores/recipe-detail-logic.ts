import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type { RecipeApis } from "../abstractions/api/recipe-apis";
import type {
  RecipeCheckResultDto,
  RecipeDetailsDto,
  RecipeState,
} from "../model/dtos/recipe";
import type {
  RecipeUpdateRequest,
  UpdateRecipePlaceholderValueRequest,
} from "../model/vms/recipe";

export interface RecipeDetailStore {
  recipe: RecipeDetailsDto | null;
  recipeLoading: boolean;
  recipeErrors: ApplicationError[] | null;
  saving: boolean;
  saveErrors: ApplicationError[] | null;
  checking: boolean;
  check: RecipeCheckResultDto | null;
  checkErrors: ApplicationError[] | null;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationErrors: ApplicationError[] | null;
  specificationSaveErrors: ApplicationError[] | null;
  savingSpecification: boolean;

  loadRecipe: (recipeId: string) => Promise<void>;
  saveRecipe: (
    recipeId: string,
    input: RecipeUpdateRequest,
  ) => Promise<boolean>;
  setState: (recipeId: string, state: RecipeState) => Promise<boolean>;
  checkRecipe: (recipeId: string) => Promise<void>;
  savePlaceholderValue: (
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ) => Promise<boolean>;
  loadSpecification: (key: string) => Promise<void>;
  saveSpecification: (
    key: string,
    update: UpdateSpecificationRequest,
  ) => Promise<boolean>;
  clearErrors: () => void;
}

export function createRecipeDetailStore(
  apis: RecipeApis,
): StoreApi<RecipeDetailStore> {
  return createStore<RecipeDetailStore>((set, get) => ({
    recipe: null,
    recipeLoading: false,
    recipeErrors: null,
    saving: false,
    saveErrors: null,
    checking: false,
    check: null,
    checkErrors: null,
    specification: undefined,
    specificationLoading: false,
    specificationErrors: null,
    specificationSaveErrors: null,
    savingSpecification: false,

    loadRecipe: async (recipeId) => {
      set({
        recipeLoading: true,
        recipeErrors: null,
        recipe: null,
        check: null,
        checkErrors: null,
        specification: undefined,
        specificationErrors: null,
        specificationSaveErrors: null,
      });
      try {
        const recipe = await apis.getRecipe(recipeId);
        set({ recipe, recipeLoading: false });
      } catch (error) {
        set({ recipeErrors: toApplicationErrors(error), recipeLoading: false });
      }
    },

    saveRecipe: async (recipeId, input) => {
      set({ saving: true, saveErrors: null });
      try {
        const recipe = await apis.saveRecipe(recipeId, input);
        set({ recipe, saving: false, check: null });
        return true;
      } catch (error) {
        set({ saveErrors: toApplicationErrors(error), saving: false });
        return false;
      }
    },

    setState: async (recipeId, state) => {
      set({ saving: true, saveErrors: null });
      try {
        const recipe = await apis.setRecipeState(recipeId, state);
        set({ recipe, saving: false });
        return true;
      } catch (error) {
        set({ saveErrors: toApplicationErrors(error), saving: false });
        return false;
      }
    },

    checkRecipe: async (recipeId) => {
      set({ checking: true, checkErrors: null });
      try {
        const check = await apis.checkRecipe(recipeId);
        set({ check, checking: false });
      } catch (error) {
        set({ checkErrors: toApplicationErrors(error), checking: false });
      }
    },

    savePlaceholderValue: async (
      recipeId,
      module,
      capabilityTypeId,
      capabilityId,
      componentId,
      placeholderId,
      update,
    ) => {
      set({ saving: true, saveErrors: null });
      try {
        const stored = await apis.setPlaceholderValue(
          recipeId,
          module,
          capabilityTypeId,
          capabilityId,
          componentId,
          placeholderId,
          update,
        );
        const current = get().recipe;
        if (current) {
          set({
            recipe: {
              ...current,
              capabilities: current.capabilities.map((capability) => {
                if (
                  capability.module !== module ||
                  capability.capabilityTypeId !== capabilityTypeId ||
                  capability.id !== capabilityId
                ) {
                  return capability;
                }

                return {
                  ...capability,
                  components: capability.components.map((component) => {
                    if (component.componentId !== componentId) {
                      return component;
                    }

                    const exists = component.placeholderValues.some(
                      (value) => value.id === placeholderId,
                    );
                    const nextValue = {
                      id: placeholderId,
                      content: stored.content,
                      sha256: stored.sha256,
                    };
                    return {
                      ...component,
                      placeholderValues: exists
                        ? component.placeholderValues.map((value) =>
                            value.id === placeholderId ? nextValue : value,
                          )
                        : [...component.placeholderValues, nextValue],
                    };
                  }),
                };
              }),
            },
            check: null,
          });
        }
        set({ saving: false });
        return true;
      } catch (error) {
        set({ saveErrors: toApplicationErrors(error), saving: false });
        return false;
      }
    },

    loadSpecification: async (key) => {
      set({
        specificationLoading: true,
        specificationErrors: null,
        specification: undefined,
      });
      try {
        const specification = await apis.getSpecification(key);
        set({ specification, specificationLoading: false });
      } catch (error) {
        set({
          specificationErrors: toApplicationErrors(error),
          specificationLoading: false,
        });
      }
    },

    saveSpecification: async (key, update) => {
      set({ savingSpecification: true, specificationSaveErrors: null });
      try {
        await apis.saveSpecification(key, update);
        set({
          specification: {
            key,
            content: update.content,
          },
          savingSpecification: false,
        });
        return true;
      } catch (error) {
        set({
          specificationSaveErrors: toApplicationErrors(error),
          savingSpecification: false,
        });
        return false;
      }
    },

    clearErrors: () =>
      set({
        recipeErrors: null,
        saveErrors: null,
        checkErrors: null,
        specificationErrors: null,
        specificationSaveErrors: null,
      }),
  }));
}

import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { RecipeApis } from "../abstractions/api/recipe-apis";
import type { RecipeSummaryDto } from "../model/dtos/recipe";

export interface RecipesStore {
  recipes: RecipeSummaryDto[];
  recipesLoading: boolean;
  recipesErrors: ApplicationError[] | null;
  creating: boolean;
  createErrors: ApplicationError[] | null;

  loadRecipes: (query?: string) => Promise<void>;
  createRecipe: (recipeId: string) => Promise<boolean>;
  clearErrors: () => void;
}

export function createRecipesStore(apis: RecipeApis): StoreApi<RecipesStore> {
  return createStore<RecipesStore>((set) => ({
    recipes: [],
    recipesLoading: false,
    recipesErrors: null,
    creating: false,
    createErrors: null,

    loadRecipes: async (query) => {
      set({ recipesLoading: true, recipesErrors: null });
      try {
        const recipes = await apis.listRecipes(query);
        set({ recipes, recipesLoading: false });
      } catch (error) {
        set({ recipesErrors: toApplicationErrors(error), recipesLoading: false });
      }
    },

    createRecipe: async (recipeId) => {
      set({ creating: true, createErrors: null });
      try {
        await apis.saveRecipe(recipeId, {
          state: "pending",
          capabilities: [],
        });
        const recipes = await apis.listRecipes();
        set({ recipes, creating: false });
        return true;
      } catch (error) {
        set({ createErrors: toApplicationErrors(error), creating: false });
        return false;
      }
    },

    clearErrors: () => set({ recipesErrors: null, createErrors: null }),
  }));
}

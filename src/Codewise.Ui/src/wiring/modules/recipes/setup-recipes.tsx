import type { ReactElement } from "react";
import type { StoreApi } from "zustand/vanilla";

import type { RecipeDetailStore, RecipesStore } from "@/modules/recipes";
import { RecipeRoutes } from "@/modules/recipes";

export function setupRecipes(
  recipesStore: StoreApi<RecipesStore>,
  recipeDetailStore: StoreApi<RecipeDetailStore>,
): ReactElement {
  return (
    <RecipeRoutes
      recipesStore={recipesStore}
      recipeDetailStore={recipeDetailStore}
    />
  );
}

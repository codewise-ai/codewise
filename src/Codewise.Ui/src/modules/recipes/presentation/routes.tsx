import { Route, Routes } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import type { RecipeDetailStore } from "../application/stores/recipe-detail-logic";
import type { RecipesStore } from "../application/stores/recipes-logic";
import { RecipeDetailPage } from "./components/pages/RecipeDetailPage";
import { RecipesPage } from "./components/pages/RecipesPage";

export function RecipeRoutes({
  recipesStore,
  recipeDetailStore,
}: {
  recipesStore: StoreApi<RecipesStore>;
  recipeDetailStore: StoreApi<RecipeDetailStore>;
}) {
  return (
    <Routes>
      <Route index element={<RecipesPage store={recipesStore} />} />
      <Route
        path=":recipeId"
        element={<RecipeDetailPage store={recipeDetailStore} />}
      />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

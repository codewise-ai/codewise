import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { RecipesStore } from "../../application/stores/recipes-logic";

export function useRecipesLogic(store: StoreApi<RecipesStore>) {
  const state = useStore(store);
  const navigate = useNavigate();
  const [searchTerm, setSearchTerm] = useState("");

  useEffect(() => {
    void state.loadRecipes();
  }, [state.loadRecipes]);

  const search = (value: string) => {
    setSearchTerm(value);
    void state.loadRecipes(value);
  };

  const clearSearch = () => {
    setSearchTerm("");
    void state.loadRecipes();
  };

  const createRecipe = async (recipeId: string) => {
    const trimmed = recipeId.trim();
    if (!trimmed) {
      return;
    }

    const created = await state.createRecipe(trimmed);
    if (created) {
      navigate(`/development/recipes/${encodeURIComponent(trimmed)}`);
    }
  };

  return {
    recipes: state.recipes,
    searchTerm,
    search,
    clearSearch,
    loading: state.recipesLoading,
    errors: state.recipesErrors,
    creating: state.creating,
    createErrors: state.createErrors,
    createRecipe,
  };
}

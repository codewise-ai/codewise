import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { buildRecipePrompt } from "@/modules/shared/application/services/recipe-prompt";
import type { RecipeState } from "../../application/model/dtos/recipe";
import type {
  RecipeUpdateRequest,
  UpdateRecipePlaceholderValueRequest,
} from "../../application/model/vms/recipe";
import type { RecipeDetailStore } from "../../application/stores/recipe-detail-logic";

export function useRecipeDetailLogic(store: StoreApi<RecipeDetailStore>) {
  const { recipeId = "" } = useParams();
  const state = useStore(store);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    if (recipeId) {
      void state.loadRecipe(recipeId);
    }
  }, [recipeId, state.loadRecipe]);

  useEffect(() => {
    if (
      recipeId &&
      state.recipe &&
      state.specification === undefined &&
      !state.specificationLoading &&
      state.specificationErrors === null
    ) {
      void state.loadSpecification(state.recipe.specificationKey);
    }
  }, [
    recipeId,
    state.recipe,
    state.specification,
    state.specificationLoading,
    state.specificationErrors,
    state.loadSpecification,
  ]);

  const copyPrompt = async () => {
    await navigator.clipboard.writeText(buildRecipePrompt({ recipeId }));
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1500);
  };

  const saveRecipe = (input: RecipeUpdateRequest) =>
    state.saveRecipe(recipeId, input);

  const setState = (nextState: RecipeState) =>
    state.setState(recipeId, nextState);

  const checkRecipe = () => state.checkRecipe(recipeId);

  const savePlaceholderValue = (
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ) =>
    state.savePlaceholderValue(
      recipeId,
      module,
      capabilityTypeId,
      capabilityId,
      componentId,
      placeholderId,
      update,
    );

  const saveSpecification = (key: string, update: UpdateSpecificationRequest) =>
    state.saveSpecification(key, update);

  const reloadSpecification = () => {
    if (state.recipe) {
      void state.loadSpecification(state.recipe.specificationKey);
    }
  };

  return {
    recipeId,
    recipe: state.recipe,
    loading: state.recipeLoading,
    errors: state.recipeErrors,
    saving: state.saving,
    saveErrors: state.saveErrors,
    checking: state.checking,
    check: state.check,
    checkErrors: state.checkErrors,
    specification: state.specification,
    specificationLoading: state.specificationLoading,
    specificationErrors: state.specificationErrors,
    specificationSaveErrors: state.specificationSaveErrors,
    savingSpecification: state.savingSpecification,
    copied,
    copyPrompt,
    saveRecipe,
    setState,
    checkRecipe,
    savePlaceholderValue,
    saveSpecification,
    reloadSpecification,
  };
}

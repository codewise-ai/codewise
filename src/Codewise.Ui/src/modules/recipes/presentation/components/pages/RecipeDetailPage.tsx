import type { StoreApi } from "zustand/vanilla";

import type { RecipeDetailStore } from "../../../application/stores/recipe-detail-logic";
import { useRecipeDetailLogic } from "../../hooks/useRecipeDetailLogic";
import { RecipeDetailTemplate } from "../templates/RecipeDetailTemplate";

export function RecipeDetailPage({
  store,
}: {
  store: StoreApi<RecipeDetailStore>;
}) {
  const logic = useRecipeDetailLogic(store);

  return (
    <RecipeDetailTemplate
      recipeId={logic.recipeId}
      recipe={logic.recipe}
      loading={logic.loading}
      errors={logic.errors}
      saving={logic.saving}
      saveErrors={logic.saveErrors}
      checking={logic.checking}
      check={logic.check}
      checkErrors={logic.checkErrors}
      copied={logic.copied}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationErrors={logic.specificationErrors}
      specificationSaveErrors={logic.specificationSaveErrors}
      savingSpecification={logic.savingSpecification}
      onReloadSpecification={logic.reloadSpecification}
      onCopyPrompt={logic.copyPrompt}
      onSaveRecipe={logic.saveRecipe}
      onSetState={logic.setState}
      onCheck={logic.checkRecipe}
      onSavePlaceholderValue={logic.savePlaceholderValue}
      onSaveSpecification={logic.saveSpecification}
    />
  );
}

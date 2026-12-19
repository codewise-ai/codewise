import type { StoreApi } from "zustand/vanilla";

import type { RecipesStore } from "../../../application/stores/recipes-logic";
import { useRecipesLogic } from "../../hooks/useRecipesLogic";
import { RecipesTemplate } from "../templates/RecipesTemplate";

/** Workspace-level recipes (change plans). */
export function RecipesPage({ store }: { store: StoreApi<RecipesStore> }) {
  const logic = useRecipesLogic(store);

  return (
    <RecipesTemplate
      recipes={logic.recipes}
      searchTerm={logic.searchTerm}
      onSearch={logic.search}
      onClearSearch={logic.clearSearch}
      loading={logic.loading}
      errors={logic.errors}
      creating={logic.creating}
      createErrors={logic.createErrors}
      onCreate={logic.createRecipe}
    />
  );
}

/**
 * Cross-boundary read contract. The contract lives in `shared` so a consumer
 * never imports the owning feature: the owning module implements it, and the
 * composition root injects it where the consumer needs it.
 *
 * Recipes are workspace-level change plans; each summary lists the modules it
 * affects so Development can filter them per selected module.
 */
export interface RecipeSummaryView {
  id: string;
  name: string;
  state: "pending" | "in-progress" | "done";
  capabilityCount: number;
  componentCount: number;
  modules: string[];
}

export interface RecipeProvider {
  listRecipes(query?: string): Promise<RecipeSummaryView[]>;
}

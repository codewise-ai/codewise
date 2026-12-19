import type { RecipeApis } from "../abstractions/api/recipe-apis";
import type {
  RecipeProvider,
  RecipeSummaryView,
} from "@/modules/shared/application/abstractions/provider/recipe-provider";

/** Workspace recipe provider consumed by Development. */
export class RecipeProviderImpl implements RecipeProvider {
  constructor(private readonly recipeApis: RecipeApis) {}

  async listRecipes(query?: string): Promise<RecipeSummaryView[]> {
    const summaries = await this.recipeApis.listRecipes(query);
    return summaries.map((summary) => ({
      id: summary.id,
      name: summary.name,
      state: summary.state,
      capabilityCount: summary.capabilityCount,
      componentCount: summary.componentCount,
      modules: summary.modules,
    }));
  }
}

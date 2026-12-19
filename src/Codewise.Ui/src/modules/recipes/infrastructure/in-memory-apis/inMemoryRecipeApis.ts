import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type { RecipeApis } from "../../application/abstractions/api/recipe-apis";
import type {
  RecipeCheckResultDto,
  RecipeDetailsDto,
  RecipePlaceholderValueContentDto,
  RecipeState,
  RecipeSummaryDto,
} from "../../application/model/dtos/recipe";
import type {
  RecipeUpdateRequest,
  UpdateRecipePlaceholderValueRequest,
} from "../../application/model/vms/recipe";

/** Fixture-mode recipe adapter: recipes are workspace data, so the demo starts empty. */
export class InMemoryRecipeApis implements RecipeApis {
  private readonly recipes = new Map<string, RecipeDetailsDto>();
  private readonly specifications = new Map<string, string>();
  private readonly values = new Map<string, RecipePlaceholderValueContentDto>();

  async listRecipes(query?: string): Promise<RecipeSummaryDto[]> {
    const term = query?.trim().toLowerCase() ?? "";
    return [...this.recipes.values()]
      .filter(
        (recipe) =>
          term.length === 0 ||
          recipe.id.toLowerCase().includes(term) ||
          recipe.name.toLowerCase().includes(term) ||
          recipe.capabilities.some(
            (capability) =>
              capability.id.toLowerCase().includes(term) ||
              capability.module.toLowerCase().includes(term),
          ),
      )
      .map((recipe) => ({
        id: recipe.id,
        name: recipe.name,
        state: recipe.state,
        capabilityCount: recipe.capabilities.length,
        componentCount: recipe.capabilities.reduce(
          (total, capability) => total + capability.components.length,
          0,
        ),
        modules: [
          ...new Set(recipe.capabilities.map((capability) => capability.module)),
        ].sort(),
      }));
  }

  async getRecipe(recipeId: string): Promise<RecipeDetailsDto> {
    const recipe = this.recipes.get(recipeId);
    if (!recipe) {
      throw new Error(`Recipe '${recipeId}' was not found.`);
    }

    return recipe;
  }

  async saveRecipe(
    recipeId: string,
    input: RecipeUpdateRequest,
  ): Promise<RecipeDetailsDto> {
    const existing = this.recipes.get(recipeId);
    const recipe: RecipeDetailsDto = {
      id: recipeId,
      name: input.name?.trim() || existing?.name || recipeId,
      state: input.state ?? existing?.state ?? "pending",
      specificationKey: `@RECIPES/${recipeId}`,
      capabilities: (input.capabilities ?? []).map((capability) => ({
        module: capability.module,
        action: capability.action,
        id: capability.id,
        name: capability.name?.trim() || capability.id,
        capabilityTypeId: capability.capabilityTypeId,
        components: capability.components.map((component) => ({
          action: component.action,
          componentId: component.componentId,
          name: component.name?.trim() || component.componentId,
          boundaryId: component.boundaryId,
          slotId: component.slotId ?? null,
          layerId: component.layerId ?? null,
          componentTypeId: component.componentTypeId ?? null,
          placeholderValues: (component.placeholderValues ?? []).map((value) => {
            const stored = this.values.get(
              `${recipeId}/${capability.module}/${capability.capabilityTypeId}/${capability.id}/${component.componentId}/${value.id}`,
            );
            return {
              id: value.id,
              content: stored?.content ?? null,
              sha256: value.sha256,
            };
          }),
        })),
      })),
    };
    this.recipes.set(recipeId, recipe);
    return recipe;
  }

  async setRecipeState(
    recipeId: string,
    state: RecipeState,
  ): Promise<RecipeDetailsDto> {
    const recipe = await this.getRecipe(recipeId);
    recipe.state = state;
    return recipe;
  }

  async checkRecipe(recipeId: string): Promise<RecipeCheckResultDto> {
    const recipe = await this.getRecipe(recipeId);
    const items = recipe.capabilities.flatMap((capability) => [
      {
        module: capability.module,
        capabilityTypeId: capability.capabilityTypeId,
        capabilityId: capability.id,
        componentId: null,
        action: capability.action,
        status: "unknown",
        message: "Fixture check does not inspect the live model.",
      },
      ...capability.components.map((component) => ({
        module: capability.module,
        capabilityTypeId: capability.capabilityTypeId,
        capabilityId: capability.id,
        componentId: component.componentId,
        action: component.action,
        status: "unknown",
        message: "Fixture check does not inspect the live model.",
      })),
    ]);
    return { recipeId, isValid: true, issues: [], items };
  }

  async getPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<RecipePlaceholderValueContentDto | null> {
    return (
      this.values.get(
        `${recipeId}/${module}/${capabilityTypeId}/${capabilityId}/${componentId}/${placeholderId}`,
      ) ?? null
    );
  }

  async setPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ): Promise<RecipePlaceholderValueContentDto> {
    const stored: RecipePlaceholderValueContentDto = {
      placeholderId,
      content: update.content,
      sha256: `fixture-${update.content.length}`,
    };
    this.values.set(
      `${recipeId}/${module}/${capabilityTypeId}/${capabilityId}/${componentId}/${placeholderId}`,
      stored,
    );
    const recipe = this.recipes.get(recipeId);
    if (recipe) {
      for (const capability of recipe.capabilities) {
        if (
          capability.module !== module ||
          capability.capabilityTypeId !== capabilityTypeId ||
          capability.id !== capabilityId
        ) {
          continue;
        }

        for (const component of capability.components) {
          if (component.componentId !== componentId) {
            continue;
          }

          const existing = component.placeholderValues.find(
            (value) => value.id === placeholderId,
          );
          if (existing) {
            existing.content = stored.content;
            existing.sha256 = stored.sha256;
          } else {
            component.placeholderValues.push({
              id: placeholderId,
              content: stored.content,
              sha256: stored.sha256,
            });
          }
        }
      }
    }

    return stored;
  }

  async getSpecification(key: string): Promise<SpecificationDto> {
    return { key, content: this.specifications.get(key) ?? null };
  }

  async saveSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void> {
    this.specifications.set(key, update.content);
  }
}

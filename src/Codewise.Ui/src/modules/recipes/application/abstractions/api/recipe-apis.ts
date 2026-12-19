import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  RecipeCheckResultDto,
  RecipeDetailsDto,
  RecipePlaceholderValueContentDto,
  RecipeState,
  RecipeSummaryDto,
} from "../../model/dtos/recipe";
import type {
  RecipeUpdateRequest,
  UpdateRecipePlaceholderValueRequest,
} from "../../model/vms/recipe";

/**
 * Workspace-level recipe port: change plans that can span modules, their state,
 * specification, check result and component placeholder values.
 */
export interface RecipeApis {
  listRecipes(query?: string): Promise<RecipeSummaryDto[]>;
  getRecipe(recipeId: string): Promise<RecipeDetailsDto>;
  saveRecipe(
    recipeId: string,
    input: RecipeUpdateRequest,
  ): Promise<RecipeDetailsDto>;
  setRecipeState(
    recipeId: string,
    state: RecipeState,
  ): Promise<RecipeDetailsDto>;
  checkRecipe(recipeId: string): Promise<RecipeCheckResultDto>;
  getPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<RecipePlaceholderValueContentDto | null>;
  setPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ): Promise<RecipePlaceholderValueContentDto>;
  getSpecification(key: string): Promise<SpecificationDto>;
  saveSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void>;
}

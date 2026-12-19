import type { RecipeAction, RecipeState } from "../dtos/recipe";

export interface RecipePlaceholderValueInput {
  id: string;
  sha256: string;
}

export interface RecipeComponentInput {
  action: RecipeAction;
  componentId: string;
  name?: string | null;
  boundaryId: string;
  slotId?: string | null;
  layerId?: string | null;
  componentTypeId?: string | null;
  placeholderValues?: RecipePlaceholderValueInput[] | null;
}

export interface RecipeCapabilityInput {
  module: string;
  action: RecipeAction;
  id: string;
  name?: string | null;
  capabilityTypeId: string;
  components: RecipeComponentInput[];
}

export interface RecipeUpdateRequest {
  name?: string | null;
  state?: RecipeState;
  capabilities?: RecipeCapabilityInput[];
}

export interface UpdateRecipePlaceholderValueRequest {
  content: string;
  expectedSha256: string | null;
}

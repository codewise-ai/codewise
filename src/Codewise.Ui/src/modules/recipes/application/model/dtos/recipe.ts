export type RecipeState = "pending" | "in-progress" | "done";

export type RecipeAction = "add" | "update" | "remove";

export interface RecipePlaceholderValueDto {
  id: string;
  content: string | null;
  sha256: string | null;
}

export interface RecipeComponentDto {
  action: RecipeAction;
  componentId: string;
  name: string;
  boundaryId: string;
  slotId: string | null;
  layerId: string | null;
  componentTypeId: string | null;
  placeholderValues: RecipePlaceholderValueDto[];
}

export interface RecipeCapabilityDto {
  module: string;
  action: RecipeAction;
  id: string;
  name: string;
  capabilityTypeId: string;
  components: RecipeComponentDto[];
}

export interface RecipeDetailsDto {
  id: string;
  name: string;
  state: RecipeState;
  specificationKey: string;
  capabilities: RecipeCapabilityDto[];
}

export interface RecipeSummaryDto {
  id: string;
  name: string;
  state: RecipeState;
  capabilityCount: number;
  componentCount: number;
  modules: string[];
}

export interface RecipeCheckIssueDto {
  path: string;
  severity: string;
  message: string;
}

export interface RecipeCheckItemDto {
  module: string;
  capabilityTypeId: string;
  capabilityId: string;
  componentId: string | null;
  action: RecipeAction;
  status: string;
  message: string;
}

export interface RecipeCheckResultDto {
  recipeId: string;
  isValid: boolean;
  issues: RecipeCheckIssueDto[];
  items: RecipeCheckItemDto[];
}

export interface RecipePlaceholderValueContentDto {
  placeholderId: string;
  content: string | null;
  sha256: string | null;
}

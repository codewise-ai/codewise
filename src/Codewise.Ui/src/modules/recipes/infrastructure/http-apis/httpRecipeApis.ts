import type { HttpClient } from "@/modules/shared/infrastructure/http/httpClient";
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

interface SpecificationResponse {
  content?: string | null;
  sha256?: string | null;
}

function encodeSegment(segment: string): string {
  return encodeURIComponent(segment);
}

const API = {
  recipes: (query?: string) =>
    query && query.trim().length > 0
      ? `/recipes?q=${encodeURIComponent(query.trim())}`
      : "/recipes",
  recipe: (recipeId: string) => `/recipes/${encodeSegment(recipeId)}`,
  recipeState: (recipeId: string) =>
    `/recipes/${encodeSegment(recipeId)}/state`,
  recipeCheck: (recipeId: string) =>
    `/recipes/${encodeSegment(recipeId)}/check`,
  placeholderValue: (
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
  ) =>
    `/recipes/${encodeSegment(recipeId)}/capabilities/${encodeSegment(
      module,
    )}/${encodeSegment(capabilityTypeId)}/${encodeSegment(
      capabilityId,
    )}/components/${encodeSegment(componentId)}/placeholder-values/${encodeSegment(
      placeholderId,
    )}`,
  specification: (key: string) =>
    `/specifications/${key
      .split("/")
      .map((segment) => encodeURIComponent(segment))
      .join("/")}`,
} as const;

function isNotFound(error: unknown): boolean {
  return (
    Array.isArray(error) &&
    error.some(
      (item) =>
        typeof item === "object" &&
        item !== null &&
        (item as { subject?: string }).subject === "Not found",
    )
  );
}

export class HttpRecipeApis implements RecipeApis {
  private readonly specificationTokens = new Map<string, string | null>();

  constructor(private readonly httpClient: HttpClient) {}

  listRecipes(query?: string): Promise<RecipeSummaryDto[]> {
    return this.httpClient.get<RecipeSummaryDto[]>(API.recipes(query));
  }

  getRecipe(recipeId: string): Promise<RecipeDetailsDto> {
    return this.httpClient.get<RecipeDetailsDto>(API.recipe(recipeId));
  }

  saveRecipe(
    recipeId: string,
    input: RecipeUpdateRequest,
  ): Promise<RecipeDetailsDto> {
    return this.httpClient.put<RecipeDetailsDto>(API.recipe(recipeId), input);
  }

  setRecipeState(
    recipeId: string,
    state: RecipeState,
  ): Promise<RecipeDetailsDto> {
    return this.httpClient.put<RecipeDetailsDto>(API.recipeState(recipeId), {
      state,
    });
  }

  checkRecipe(recipeId: string): Promise<RecipeCheckResultDto> {
    return this.httpClient.post<RecipeCheckResultDto>(
      API.recipeCheck(recipeId),
    );
  }

  async getPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<RecipePlaceholderValueContentDto | null> {
    try {
      return await this.httpClient.get<RecipePlaceholderValueContentDto>(
        API.placeholderValue(
          recipeId,
          module,
          capabilityTypeId,
          capabilityId,
          componentId,
          placeholderId,
        ),
      );
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  setPlaceholderValue(
    recipeId: string,
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ): Promise<RecipePlaceholderValueContentDto> {
    return this.httpClient.put<RecipePlaceholderValueContentDto>(
      API.placeholderValue(
        recipeId,
        module,
        capabilityTypeId,
        capabilityId,
        componentId,
        placeholderId,
      ),
      update,
    );
  }

  async getSpecification(key: string): Promise<SpecificationDto> {
    try {
      const document = await this.httpClient.get<SpecificationResponse>(
        API.specification(key),
      );
      this.specificationTokens.set(key, document.sha256 ?? null);
      return { key, content: document.content ?? null };
    } catch (error) {
      if (isNotFound(error)) {
        this.specificationTokens.delete(key);
        return { key, content: null };
      }

      throw error;
    }
  }

  async saveSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void> {
    const response = await this.httpClient.put<SpecificationResponse>(
      API.specification(key),
      {
        content: update.content,
        expectedSha256: this.specificationTokens.get(key) ?? null,
      },
    );
    this.specificationTokens.set(key, response.sha256 ?? null);
  }
}

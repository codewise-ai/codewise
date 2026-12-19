import type { ApplicationError } from "@/common/model/types/error";
import type { HttpClient } from "@/modules/shared/infrastructure/http/httpClient";
import type { DevelopmentApis } from "../../application/abstractions/api/development-apis";
import type {
  ComponentDetailsDto,
  PlaceholderValueDto,
} from "../../application/model/dtos/development";
import type { UpdateComponentRequest } from "../../application/model/vms/component";
import type { UpdatePlaceholderValueRequest } from "../../application/model/vms/placeholder-value";
import { API_ENDPOINTS } from "../constants/API_ENDPOINTS";

interface ComponentDetailsResponse {
  moduleId?: string;
  moduleName?: string;
  layerId?: string;
  layerName?: string;
  componentTypeId?: string;
  componentTypeName?: string;
  componentId?: string;
  name?: string;
  boundaryId?: string;
  boundaryName?: string;
  boundaryTargetId?: string;
  sourcePath?: string | null;
  sourceSha256?: string | null;
  placeholderValues?: Array<{ id?: string; sha256?: string }> | null;
}

interface PlaceholderValueResponse {
  placeholderId?: string;
  content?: string | null;
  sha256?: string | null;
}

export class HttpDevelopmentApis implements DevelopmentApis {
  constructor(private readonly httpClient: HttpClient) {}

  async getComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ): Promise<ComponentDetailsDto | null> {
    try {
      const response = await this.httpClient.get<ComponentDetailsResponse>(
        API_ENDPOINTS.component(moduleId, layerId, componentTypeId, componentId),
      );

      return toComponentDetails(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async updateComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    input: UpdateComponentRequest,
  ): Promise<ComponentDetailsDto> {
    const response = await this.httpClient.put<ComponentDetailsResponse>(
      API_ENDPOINTS.component(moduleId, layerId, componentTypeId, componentId),
      input,
    );

    return toComponentDetails(response);
  }

  async getPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<PlaceholderValueDto> {
    const response = await this.httpClient.get<PlaceholderValueResponse>(
      API_ENDPOINTS.placeholderValue(
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
      ),
    );

    return toPlaceholderValue(response, placeholderId);
  }

  async setPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
    update: UpdatePlaceholderValueRequest,
  ): Promise<PlaceholderValueDto> {
    const response = await this.httpClient.put<PlaceholderValueResponse>(
      API_ENDPOINTS.placeholderValue(
        moduleId,
        layerId,
        componentTypeId,
        componentId,
        placeholderId,
      ),
      update,
    );

    return toPlaceholderValue(response, placeholderId);
  }
}

function toComponentDetails(
  response: ComponentDetailsResponse,
): ComponentDetailsDto {
  if (!response.componentId && !response.name) {
    throw new Error("The component response was empty.");
  }

  return {
    moduleId: response.moduleId ?? "",
    moduleName: response.moduleName ?? "",
    layerId: response.layerId ?? "",
    layerName: response.layerName ?? "",
    componentTypeId: response.componentTypeId ?? "",
    componentTypeName: response.componentTypeName ?? "",
    componentId: response.componentId ?? "",
    name: response.name ?? "",
    boundaryId: response.boundaryId ?? "",
    boundaryName: response.boundaryName ?? "",
    boundaryTargetId: response.boundaryTargetId ?? "",
    sourcePath: response.sourcePath ?? null,
    sourceSha256: response.sourceSha256 ?? null,
    placeholderValues: (response.placeholderValues ?? [])
      .filter((item): item is { id: string; sha256: string } =>
        typeof item.id === "string" && typeof item.sha256 === "string",
      )
      .map((item) => ({ id: item.id, sha256: item.sha256 })),
  };
}

function toPlaceholderValue(
  response: PlaceholderValueResponse,
  placeholderId: string,
): PlaceholderValueDto {
  return {
    placeholderId: response.placeholderId ?? placeholderId,
    content: response.content ?? null,
    sha256: response.sha256 ?? null,
  };
}

function isNotFound(error: unknown): boolean {
  return (
    Array.isArray(error) &&
    error.some(
      (item) =>
        typeof item === "object" &&
        item !== null &&
        (item as ApplicationError).subject === "Not found",
    )
  );
}

import type { ApplicationError } from "@/common/model/types/error";
import type { HttpClient } from "@/modules/shared/infrastructure/http/httpClient";
import type { ArchitectureDesignApis } from "../../application/abstractions/api/architecture-design-apis";
import type { CreateBoundaryRequest, UpdateBoundaryRequest } from "../../application/model/vms/boundary";
import type { UpdateCapabilityRequest } from "../../application/model/vms/capability";
import type { UpdateComponentTypeRequest } from "../../application/model/vms/component-type";
import type {
  CreateCapabilityTypeRequest,
  CreateComponentTypeRequest,
  CreateLayerRequest,
  CreateModuleRequest,
  UpdateCapabilityTypeRequest,
  UpdateLayerRequest,
} from "../../application/model/vms/creation";
import type {
  CapabilitySlotRequest,
  PreviewSlotComponentRequest,
  UpdateCapabilitySlotRequest,
} from "../../application/model/vms/slot";
import type { UpdateTemplateRequest } from "../../application/model/vms/template";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  ArchitectureCatalogDto,
  ArchitectureModelDto,
  BoundaryBindingDetailsDto,
  BoundaryBindingDto,
  BoundaryDto,
  CreateBoundaryBindingRequest,
  UpdateBoundaryBindingRequest,
  BoundaryDetailsDto,
  CapabilitySlotDetailsDto,
  CapabilitySlotDto,
  CapabilityTypeCreationResultDto,
  CapabilityTypeDto,
  ComponentDto,
  ComponentPreviewDto,
  ComponentTypeDetailsDto,
  ComponentTypeCreationResultDto,
  ComponentTypeDto,
  DeclaredFieldDto,
  DeclaredPlaceholderDto,
  LayerDetailsDto,
  LayerDto,
  ModelReferenceDto,
  ModuleCreationResultDto,
  ModuleDto,
  PlaceholderDto,
  PlaceholderFieldDto,
  TemplateAssetDto,
  TemplateWriteResultDto,
} from "../../application/model/dtos/architecture-design";
import { API_ENDPOINTS } from "../constants/API_ENDPOINTS";

interface ReferenceNode {
  id: string;
  name: string;
  key?: string | null;
}

interface DependencyNode extends ReferenceNode {
  kind?: string | null;
}

interface BoundaryBindingNode extends ReferenceNode {
  targetBoundaryId?: string | null;
  target?: ReferenceNode | null;
}

interface ComponentNode extends ReferenceNode {
  boundaryBinding?: BoundaryBindingNode | null;
  boundary?: ReferenceNode | null;
  sourceFile?: { path: string; sha256?: string | null } | null;
  placeholderValues?: Array<{ id?: string; sha256?: string }> | null;
}

interface PlaceholderFieldNode {
  id: string;
  name?: string | null;
  valueType?: string | null;
  required?: boolean | null;
  many?: boolean | null;
  fields?: PlaceholderFieldNode[] | null;
}

interface PlaceholderNode extends ReferenceNode {
  valueType?: string | null;
  many?: boolean | null;
  fields?: PlaceholderFieldNode[] | null;
}

interface ComponentTypeNode extends ReferenceNode {
  kind?: string | null;
  isIncomplete?: boolean;
  requiresTemplate?: boolean;
  cardinality?: string | null;
  filePathTemplate?: string | null;
  baseComponentType?: ReferenceNode | null;
  placeholders?: PlaceholderNode[] | null;
  components?: ComponentNode[] | null;
}

interface LayerNode extends ReferenceNode {
  kind?: string | null;
  dependencies?: DependencyNode[] | null;
  componentTypes?: ComponentTypeNode[] | null;
}

interface BoundaryNode extends ReferenceNode {
  parentBoundaryId?: string | null;
  dependencies?: DependencyNode[] | null;
}

interface CapabilitySlotNode extends ReferenceNode {
  optional?: boolean;
  componentType?: ReferenceNode | null;
  placeholderValues?: Array<{ id?: string; content?: string }> | null;
}

interface CapabilityComponentNode {
  slotId?: string;
  componentId?: string;
  layerId?: string;
  boundaryId?: string;
  component?: ReferenceNode | null;
  slot?: { id: string } | null;
  layer?: ReferenceNode | null;
}

interface CapabilityNode extends ReferenceNode {
  components?: CapabilityComponentNode[] | null;
}

interface CapabilityTypeNode extends ReferenceNode {
  cardinality?: string | null;
  slots?: CapabilitySlotNode[] | null;
  capabilities?: CapabilityNode[] | null;
}

interface ModuleNode extends ReferenceNode {
  architectureId?: string | null;
  rootPath?: string | null;
  boundaries?: BoundaryBindingNode[] | null;
  layers?: LayerNode[] | null;
  capabilityTypes?: CapabilityTypeNode[] | null;
}

interface ArchitectureResponse {
  data?: {
    modules?: ModuleNode[] | null;
    boundaries?: BoundaryNode[] | null;
  } | null;
  errors?: unknown[] | null;
}

interface ArchitectureCatalogNode {
  id?: string;
  name?: string;
  key?: string | null;
  layers?: Array<{
    id?: string;
    name?: string;
    key?: string | null;
    kind?: string;
    dependencies?: DependencyNode[] | null;
    componentTypes?: ComponentTypeNode[] | null;
  }> | null;
  capabilityTypes?: ReferenceNode[] | null;
}

interface ArchitecturesResponse {
  data?: { architectures?: ArchitectureCatalogNode[] | null } | null;
  errors?: unknown[] | null;
}

interface SpecificationResponse {
  content?: string | null;
  sha256?: string | null;
}

interface ComponentPreviewResponse {
  isValid?: boolean;
  content?: string | null;
  relativePath?: string | null;
  errors?: string[] | null;
  unusedPlaceholders?: string[] | null;
  unforcedPlaceholders?: DeclaredPlaceholderNode[] | null;
}

interface ComponentTypeDetailsResponse {
  architectureId?: string;
  layerId?: string;
  componentTypeId?: string;
  name?: string;
  kind?: string;
  filePathTemplate?: string | null;
  baseComponentTypeKey?: string | null;
  placeholders?: DeclaredPlaceholderNode[] | null;
  effectivePlaceholders?: DeclaredPlaceholderNode[] | null;
  effectiveFilePathTemplate?: string | null;
  componentCount?: number;
  isIncomplete?: boolean;
  requiresTemplate?: boolean;
  cardinality?: string | null;
  contentTemplateInheritedFrom?: string | null;
  filePathTemplateInheritedFrom?: string | null;
}

interface DeclaredPlaceholderNode {
  id?: string;
  name?: string;
  valueType?: string;
  many?: boolean;
  fields?: DeclaredFieldNode[] | null;
}

interface DeclaredFieldNode {
  id?: string;
  valueType?: string;
  name?: string | null;
  required?: boolean | null;
  many?: boolean;
  fields?: DeclaredFieldNode[] | null;
}

interface TemplateAssetResponse {
  content?: string;
  sha256?: string;
}

interface LayerDetailsResponse {
  architectureId?: string;
  architectureName?: string;
  layerId?: string;
  name?: string;
  kind?: string;
  dependencies?: DependencyNode[] | null;
  effectiveDependencies?: DependencyNode[] | null;
}

interface BoundaryBindingDetailsResponse {
  moduleId?: string;
  bindingId?: string;
  name?: string;
  targetBoundaryId?: string;
}

interface BoundaryDetailsResponse {
  boundaryId?: string;
  name?: string;
  parentBoundaryId?: string | null;
  dependencies?: DependencyNode[] | null;
  effectiveDependencies?: DependencyNode[] | null;
}

interface ComponentTypeCreationResponse {
  architectureId?: string;
  layerId?: string;
  componentTypeId?: string;
  name?: string;
  kind?: string;
  contentTemplate?: TemplateAssetResponse | null;
  isIncomplete?: boolean;
}

interface ModuleCreationResponse {
  moduleId?: string;
  name?: string;
  rootPath?: string;
}

interface CapabilityTypeCreationResponse {
  architectureId?: string;
  capabilityTypeId?: string;
  name?: string;
  cardinality?: string;
}

interface CapabilitySlotDetailsResponse {
  architectureId?: string;
  capabilityTypeId?: string;
  slotId?: string;
  optional?: boolean;
  componentTypeKey?: string | null;
  placeholderValues?: Record<string, string> | null;
}

export class HttpArchitectureDesignApis implements ArchitectureDesignApis {
  constructor(private readonly httpClient: HttpClient) {}

  async getModel(): Promise<ArchitectureModelDto> {
    const response = await this.httpClient.get<ArchitectureResponse>(
      API_ENDPOINTS.ARCHITECTURE,
    );

    if (response.errors && response.errors.length > 0) {
      throw new Error(response.errors.map((error) => String(error)).join(" "));
    }

    if (!response.data) {
      throw new Error("The architecture model response was empty.");
    }

    return {
      modules: (response.data.modules ?? []).map(toModule),
      boundaries: (response.data.boundaries ?? []).map(toBoundary),
    };
  }

  async getArchitectures(): Promise<ArchitectureCatalogDto[]> {    const response = await this.httpClient.get<ArchitecturesResponse>(
      API_ENDPOINTS.ARCHITECTURES,
    );

    if (response.errors && response.errors.length > 0) {
      throw new Error(response.errors.map((error) => String(error)).join(" "));
    }

    const reference = (node: ReferenceNode) => ({
      id: node.id ?? "",
      name: node.name ?? "",
      key: node.key ?? null,
    });

    return (response.data?.architectures ?? []).map((node) => ({
      id: node.id ?? "",
      name: node.name ?? "",
      key: node.key ?? null,
      layers: (node.layers ?? []).map((layer) => ({
        id: layer.id ?? "",
        name: layer.name ?? "",
        key: layer.key ?? null,
        kind: layer.kind ?? "",
        dependencies: (layer.dependencies ?? []).map((dependency) => ({
          id: dependency.id ?? "",
          name: dependency.name ?? "",
          kind: dependency.kind ?? null,
        })),
        componentTypes: (layer.componentTypes ?? []).map((type) => ({
          id: type.id ?? "",
          name: type.name ?? "",
          key: type.key ?? null,
          kind: type.kind ?? "",
          isIncomplete: type.isIncomplete ?? false,
          requiresTemplate: type.requiresTemplate ?? false,
          cardinality: type.cardinality ?? null,
          filePathTemplate: type.filePathTemplate ?? null,
          baseComponentType: null,
          placeholders: [],
          components: [],
        })),
      })),
      capabilityTypes: (node.capabilityTypes ?? []).map(reference),
    }));
  }

  private readonly specificationTokens = new Map<string, string | null>();

  async getSpecification(key: string): Promise<SpecificationDto> {
    try {
      const document = await this.httpClient.get<SpecificationResponse>(
        API_ENDPOINTS.specification(key),
      );

      this.specificationTokens.set(key, document.sha256 ?? null);
      return {
        key,
        content: document.content ?? null,
      };
    } catch (error) {
      if (isNotFound(error)) {
        this.specificationTokens.delete(key);
        return { key, content: null };
      }

      throw error;
    }
  }

  async putSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void> {
    const response = await this.httpClient.put<SpecificationResponse>(
      API_ENDPOINTS.specification(key),
      {
        content: update.content,
        expectedSha256: this.specificationTokens.get(key) ?? null,
      },
    );
    this.specificationTokens.set(key, response.sha256 ?? null);
  }

  async getComponentTypeDetails(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<ComponentTypeDetailsDto | null> {
    try {
      const response = await this.httpClient.get<ComponentTypeDetailsResponse>(
        API_ENDPOINTS.componentType(architectureId, layerId, componentTypeId),
      );

      return toComponentTypeDetails(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async getComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    try {
      const response = await this.httpClient.get<TemplateAssetResponse>(
        API_ENDPOINTS.componentTypePathTemplate(
          architectureId,
          layerId,
          componentTypeId,
        ),
      );

      return toTemplateAsset(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async getComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    try {
      const response = await this.httpClient.get<TemplateAssetResponse>(
        API_ENDPOINTS.componentTypeContentTemplate(
          architectureId,
          layerId,
          componentTypeId,
        ),
      );

      return toTemplateAsset(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async getComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    try {
      const response = await this.httpClient.get<TemplateAssetResponse>(
        API_ENDPOINTS.componentTypeSample(
          architectureId,
          layerId,
          componentTypeId,
        ),
      );

      return toTemplateAsset(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async previewSlotComponent(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: PreviewSlotComponentRequest,
  ): Promise<ComponentPreviewDto> {
    const response = await this.httpClient.post<ComponentPreviewResponse>(
      API_ENDPOINTS.componentTypePreview(architectureId, layerId, componentTypeId),
      input,
    );

    return {
      isValid: response.isValid ?? false,
      content: response.content ?? null,
      relativePath: response.relativePath ?? null,
      errors: response.errors ?? [],
      unusedPlaceholders: response.unusedPlaceholders ?? [],
      unforcedPlaceholders: (response.unforcedPlaceholders ?? []).map(
        toDeclaredPlaceholder,
      ),
    };
  }

  async updateComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: UpdateComponentTypeRequest,
  ): Promise<ComponentTypeDetailsDto> {
    const response = await this.httpClient.put<ComponentTypeDetailsResponse>(
      API_ENDPOINTS.componentType(architectureId, layerId, componentTypeId),
      input,
    );

    return toComponentTypeDetails(response);
  }

  async setComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    const sha256 = await this.httpClient.put<string>(
      API_ENDPOINTS.componentTypePathTemplate(
        architectureId,
        layerId,
        componentTypeId,
      ),
      update,
    );

    return { sha256 };
  }

  async setComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    const sha256 = await this.httpClient.put<string>(
      API_ENDPOINTS.componentTypeContentTemplate(
        architectureId,
        layerId,
        componentTypeId,
      ),
      update,
    );

    return { sha256 };
  }

  async setComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    const sha256 = await this.httpClient.put<string>(
      API_ENDPOINTS.componentTypeSample(
        architectureId,
        layerId,
        componentTypeId,
      ),
      update,
    );

    return { sha256 };
  }

  async createLayer(
    architectureId: string,
    input: CreateLayerRequest,
  ): Promise<LayerDetailsDto> {
    const response = await this.httpClient.post<LayerDetailsResponse>(
      API_ENDPOINTS.layers,
      {
        architectureId,
        layerId: input.layerId,
        name: input.name,
        kind: input.kind,
      },
    );

    return toLayerDetails(response);
  }

  async createArchitecture(architectureId: string, name: string): Promise<void> {
    await this.httpClient.post<unknown>(API_ENDPOINTS.architectures, {
      architectureId,
      name,
    });
  }

  async updateArchitecture(architectureId: string, name: string): Promise<void> {
    await this.httpClient.put<unknown>(API_ENDPOINTS.architecture(architectureId), {
      name,
    });
  }

  async updateLayer(
    architectureId: string,
    layerId: string,
    input: UpdateLayerRequest,
  ): Promise<void> {
    await this.httpClient.put<unknown>(API_ENDPOINTS.layer(architectureId, layerId), {
      name: input.name,
      kind: input.kind,
      dependencies: input.dependencies,
    });
  }

  async deleteModule(moduleId: string): Promise<void> {
    await this.httpClient.delete(API_ENDPOINTS.deleteModule(moduleId));
  }

  async deleteLayer(architectureId: string, layerId: string): Promise<void> {
    await this.httpClient.delete(API_ENDPOINTS.deleteLayer(architectureId, layerId));
  }

  async deleteComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<void> {
    await this.httpClient.delete(
      API_ENDPOINTS.deleteComponentType(architectureId, layerId, componentTypeId),
    );
  }

  async deleteBoundary(boundaryId: string): Promise<void> {
    await this.httpClient.delete(API_ENDPOINTS.deleteBoundary(boundaryId));
  }
  async createModule(input: CreateModuleRequest): Promise<ModuleCreationResultDto> {
    const response = await this.httpClient.post<ModuleCreationResponse>(
      API_ENDPOINTS.modules,
      {
        moduleId: input.moduleId,
        name: input.name,
        architectureId: input.architectureId,
        rootPath: input.rootPath,
      },
    );

    if (!response.moduleId && !response.name) {
      throw new Error("The module response was empty.");
    }

    return {
      moduleId: response.moduleId ?? input.moduleId,
      name: response.name ?? input.name,
      rootPath: response.rootPath ?? input.rootPath ?? ".",
    };
  }

  async createCapabilityType(
    architectureId: string,
    input: CreateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto> {
    const response = await this.httpClient.post<CapabilityTypeCreationResponse>(
      API_ENDPOINTS.capabilityTypes,
      {
        architectureId,
        capabilityTypeId: input.capabilityTypeId,
        name: input.name,
        cardinality: input.cardinality,
      },
    );

    if (!response.capabilityTypeId && !response.name) {
      throw new Error("The capability type response was empty.");
    }

    return {
      architectureId: response.architectureId ?? architectureId,
      capabilityTypeId: response.capabilityTypeId ?? input.capabilityTypeId,
      name: response.name ?? input.name,
      cardinality: response.cardinality ?? input.cardinality,
    };
  }

  async updateCapabilityType(
    architectureId: string,
    capabilityTypeId: string,
    input: UpdateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto> {
    const response = await this.httpClient.put<CapabilityTypeCreationResponse>(
      API_ENDPOINTS.capabilityType(architectureId, capabilityTypeId),
      input,
    );

    return {
      architectureId: response.architectureId ?? architectureId,
      capabilityTypeId: response.capabilityTypeId ?? capabilityTypeId,
      name: response.name ?? input.name,
      cardinality: response.cardinality ?? input.cardinality,
    };
  }

  async createCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    input: CapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto> {
    const response = await this.httpClient.post<CapabilitySlotDetailsResponse>(
      API_ENDPOINTS.capabilityTypeSlots(architectureId, capabilityTypeId),
      input,
    );

    return toCapabilitySlotDetails(response, architectureId, capabilityTypeId);
  }

  async updateCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
    input: UpdateCapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto> {
    const response = await this.httpClient.put<CapabilitySlotDetailsResponse>(
      API_ENDPOINTS.capabilityTypeSlot(architectureId, capabilityTypeId, slotId),
      input,
    );

    return toCapabilitySlotDetails(response, architectureId, capabilityTypeId);
  }

  async deleteCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
  ): Promise<void> {
    await this.httpClient.delete<void>(
      API_ENDPOINTS.capabilityTypeSlot(architectureId, capabilityTypeId, slotId),
    );
  }

  async createComponentType(
    architectureId: string,
    input: CreateComponentTypeRequest,
  ): Promise<ComponentTypeCreationResultDto> {
    const response = await this.httpClient.post<ComponentTypeCreationResponse>(
      API_ENDPOINTS.componentTypes,
      {
        architectureId,
        layerId: input.layerId,
        componentTypeId: input.componentTypeId,
        name: input.name,
        kind: input.kind,
        requiresTemplate: input.requiresTemplate,
      },
    );

    return {
      architectureId: response.architectureId ?? architectureId,
      layerId: response.layerId ?? input.layerId,
      componentTypeId: response.componentTypeId ?? input.componentTypeId,
      name: response.name ?? input.name,
      kind: response.kind ?? input.kind,
      contentTemplate: {
        content: response.contentTemplate?.content ?? "",
        sha256: response.contentTemplate?.sha256 ?? "",
      },
      isIncomplete: response.isIncomplete ?? true,
    };
  }

  async getBoundary(
    boundaryId: string,
  ): Promise<BoundaryDetailsDto | null> {
    try {
      const response = await this.httpClient.get<BoundaryDetailsResponse>(
        API_ENDPOINTS.boundary(boundaryId),
      );

      return toBoundaryDetails(response);
    } catch (error) {
      if (isNotFound(error)) {
        return null;
      }

      throw error;
    }
  }

  async createBoundaryBinding(
    moduleId: string,
    input: CreateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto> {
    const response =
      await this.httpClient.post<BoundaryBindingDetailsResponse>(
        API_ENDPOINTS.moduleBoundaries(moduleId),
        input,
      );
    return toBoundaryBindingDetails(response);
  }

  async updateBoundaryBinding(
    moduleId: string,
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto> {
    const response =
      await this.httpClient.put<BoundaryBindingDetailsResponse>(
        API_ENDPOINTS.moduleBoundary(moduleId, bindingId),
        input,
      );
    return toBoundaryBindingDetails(response);
  }

  async deleteBoundaryBinding(
    moduleId: string,
    bindingId: string,
  ): Promise<void> {
    await this.httpClient.delete<unknown>(
      API_ENDPOINTS.moduleBoundary(moduleId, bindingId),
    );
  }

  async createBoundary(
    input: CreateBoundaryRequest,
  ): Promise<BoundaryDetailsDto> {
    const response = await this.httpClient.post<BoundaryDetailsResponse>(
      API_ENDPOINTS.boundaries,
      {
        boundaryId: input.boundaryId,
        name: input.name,
        parentBoundaryId: input.parentBoundaryId,
      },
    );

    return toBoundaryDetails(response);
  }

  async updateBoundary(
    boundaryId: string,
    input: UpdateBoundaryRequest,
  ): Promise<BoundaryDetailsDto> {
    const response = await this.httpClient.put<BoundaryDetailsResponse>(
      API_ENDPOINTS.boundary(boundaryId),
      input,
    );

    return toBoundaryDetails(response);
  }

  async updateCapability(
    moduleId: string,
    capabilityTypeId: string,
    capabilityId: string,
    input: UpdateCapabilityRequest,
  ): Promise<void> {
    await this.httpClient.put<unknown>(
      API_ENDPOINTS.capability(moduleId, capabilityTypeId, capabilityId),
      input,
    );
  }
}

function toLayerDetails(
  response: LayerDetailsResponse,
): LayerDetailsDto {
  if (!response.layerId && !response.name) {
    throw new Error("The layer response was empty.");
  }

  return {
    architectureId: response.architectureId ?? "",
    architectureName: response.architectureName ?? "",
    layerId: response.layerId ?? "",
    name: response.name ?? "",
    kind: response.kind ?? "regular",
    dependencies: (response.dependencies ?? []).map(toDependency),
    effectiveDependencies: (response.effectiveDependencies ?? []).map(
      toDependency,
    ),
  };
}

function toCapabilitySlotDetails(
  response: CapabilitySlotDetailsResponse,
  architectureId: string,
  capabilityTypeId: string,
): CapabilitySlotDetailsDto {
  if (!response.slotId) {
    throw new Error("The capability slot response was empty.");
  }

  return {
    architectureId: response.architectureId ?? architectureId,
    capabilityTypeId: response.capabilityTypeId ?? capabilityTypeId,
    slotId: response.slotId,
    optional: response.optional ?? false,
    componentTypeKey: response.componentTypeKey ?? null,
    placeholderValues: response.placeholderValues ?? {},
  };
}

function toBoundaryBindingDetails(
  response: BoundaryBindingDetailsResponse,
): BoundaryBindingDetailsDto {
  if (!response.bindingId) {
    throw new Error("The boundary binding response was empty.");
  }

  return {
    moduleId: response.moduleId ?? "",
    bindingId: response.bindingId,
    name: response.name ?? response.bindingId,
    targetBoundaryId: response.targetBoundaryId ?? "",
  };
}

function toBoundaryDetails(
  response: BoundaryDetailsResponse,
): BoundaryDetailsDto {
  if (!response.boundaryId && !response.name) {
    throw new Error("The boundary response was empty.");
  }

  return {
    boundaryId: response.boundaryId ?? "",
    name: response.name ?? "",
    parentBoundaryId: response.parentBoundaryId ?? null,
    dependencies: (response.dependencies ?? []).map(toDependency),
    effectiveDependencies: (response.effectiveDependencies ?? []).map(
      toDependency,
    ),
  };
}

function toComponentTypeDetails(
  response: ComponentTypeDetailsResponse,
): ComponentTypeDetailsDto {
  if (!response.componentTypeId && !response.name) {
    throw new Error("The component type response was empty.");
  }

  return {
    architectureId: response.architectureId ?? "",
    layerId: response.layerId ?? "",
    componentTypeId: response.componentTypeId ?? "",
    name: response.name ?? "",
    kind: response.kind ?? "concrete",
    filePathTemplate: response.filePathTemplate ?? null,
    baseComponentTypeKey: response.baseComponentTypeKey ?? null,
    placeholders: (response.placeholders ?? []).map(toDeclaredPlaceholder),
    effectivePlaceholders: (response.effectivePlaceholders ?? []).map(
      toDeclaredPlaceholder,
    ),
    effectiveFilePathTemplate: response.effectiveFilePathTemplate ?? null,
    componentCount: response.componentCount ?? 0,
    isIncomplete: response.isIncomplete ?? false,
    requiresTemplate: response.requiresTemplate ?? false,
    cardinality: response.cardinality ?? "many",
    contentTemplateInheritedFrom: response.contentTemplateInheritedFrom ?? null,
    filePathTemplateInheritedFrom:
      response.filePathTemplateInheritedFrom ?? null,
  };
}

function toDeclaredPlaceholder(
  node: DeclaredPlaceholderNode,
): DeclaredPlaceholderDto {
  return {
    id: node.id ?? "",
    name: node.name ?? node.id ?? "",
    valueType: node.valueType ?? "text",
    many: node.many ?? false,
    fields: (node.fields ?? []).map(toDeclaredField),
  };
}

function toDeclaredField(node: DeclaredFieldNode): DeclaredFieldDto {
  return {
    id: node.id ?? "",
    valueType: node.valueType ?? "text",
    name: node.name ?? null,
    required: node.required ?? null,
    many: node.many ?? false,
    fields: (node.fields ?? []).map(toDeclaredField),
  };
}

function toTemplateAsset(
  response: TemplateAssetResponse | "" | null | undefined,
): TemplateAssetDto | null {
  if (
    !response ||
    typeof response !== "object" ||
    typeof response.content !== "string" ||
    typeof response.sha256 !== "string"
  ) {
    return null;
  }

  return { content: response.content, sha256: response.sha256 };
}

function toModule(node: ModuleNode): ModuleDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    architectureId: node.architectureId ?? null,
    rootPath: node.rootPath ?? ".",
    boundaries: (node.boundaries ?? []).map(toBoundaryBinding),
    layers: (node.layers ?? []).map(toLayer),
    capabilityTypes: (node.capabilityTypes ?? []).map(toCapabilityType),
  };
}

function toLayer(node: LayerNode): LayerDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    kind: node.kind ?? null,
    dependencies: (node.dependencies ?? []).map(toDependency),
    componentTypes: (node.componentTypes ?? []).map(toComponentType),
  };
}

function toComponentType(node: ComponentTypeNode): ComponentTypeDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    kind: node.kind ?? "concrete",
    isIncomplete: node.isIncomplete ?? false,
    requiresTemplate: node.requiresTemplate ?? false,
    cardinality: node.cardinality ?? null,
    filePathTemplate: node.filePathTemplate ?? null,
    baseComponentType: toReferenceOrNull(node.baseComponentType),
    placeholders: (node.placeholders ?? []).map(toPlaceholder),
    components: (node.components ?? []).map(toComponent),
  };
}

function toPlaceholder(node: PlaceholderNode): PlaceholderDto {
  return {
    id: node.id ?? "",
    name: node.name ?? node.id ?? "",
    key: node.key ?? null,
    valueType: node.valueType ?? "text",
    many: node.many ?? false,
    fields: (node.fields ?? []).map(toPlaceholderField),
  };
}

function toPlaceholderField(node: PlaceholderFieldNode): PlaceholderFieldDto {
  return {
    id: node.id ?? "",
    name: node.name ?? null,
    valueType: node.valueType ?? "text",
    required: node.required ?? null,
    many: node.many ?? false,
    fields: (node.fields ?? []).map(toPlaceholderField),
  };
}

function toBoundaryBinding(node: BoundaryBindingNode): BoundaryBindingDto {
  return {
    id: node.id ?? "",
    name: node.name ?? "",
    key: node.key ?? null,
    targetBoundaryId: node.targetBoundaryId ?? node.target?.id ?? "",
    target: node.target ? toReference(node.target) : null,
  };
}

function toComponent(node: ComponentNode): ComponentDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    boundaryBinding: node.boundaryBinding
      ? toBoundaryBinding(node.boundaryBinding)
      : null,
    boundary: node.boundary
      ? toReference(node.boundary)
      : { id: "unknown", name: "Unknown boundary" },
    sourceFile: node.sourceFile
      ? { path: node.sourceFile.path, sha256: node.sourceFile.sha256 ?? null }
      : null,
    placeholderValues: (node.placeholderValues ?? [])
      .filter(
        (value): value is { id: string; sha256: string } =>
          typeof value.id === "string" && typeof value.sha256 === "string",
      )
      .map((value) => ({ id: value.id, sha256: value.sha256 })),
  };
}

function toBoundary(node: BoundaryNode): BoundaryDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    parentBoundaryId: node.parentBoundaryId ?? null,
    dependencies: (node.dependencies ?? []).map(toDependency),
  };
}

function toCapabilityType(node: CapabilityTypeNode): CapabilityTypeDto {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    cardinality: node.cardinality ?? "many",
    slots: (node.slots ?? []).map(toCapabilitySlot),
    capabilities: (node.capabilities ?? []).map(toCapability),
  };
}

function toCapabilitySlot(node: CapabilitySlotNode): CapabilitySlotDto {
  return {
    id: node.id,
    key: node.key ?? null,
    optional: node.optional ?? false,
    componentType: node.componentType
      ? toReference(node.componentType)
      : { id: "unknown", name: "Unknown component type" },
    placeholderValues: (node.placeholderValues ?? [])
      .filter(
        (value): value is { id: string; content: string } =>
          typeof value.id === "string" &&
          typeof value.content === "string",
      )
      .map((value) => ({ id: value.id, content: value.content })),
  };
}

function toCapability(node: CapabilityNode): {
  id: string;
  name: string;
  key: string | null;
  components: Array<{
    slotId: string;
    componentId: string;
    layerId: string;
    boundaryId: string;
    component: ModelReferenceDto;
    slot: { id: string };
    layer: ModelReferenceDto | null;
  }>;
} {
  return {
    id: node.id,
    name: node.name,
    key: node.key ?? null,
    components: (node.components ?? []).map((component) => ({
      slotId: component.slotId ?? "",
      componentId: component.componentId ?? "",
      layerId: component.layerId ?? "",
      boundaryId: component.boundaryId ?? "",
      component: component.component
        ? toReference(component.component)
        : {
            id: component.componentId ?? "unknown",
            name: component.componentId ?? "Unassigned",
            key: null,
          },
      slot: { id: component.slot?.id ?? component.slotId ?? "unknown" },
      layer: component.layer
        ? toReference(component.layer)
        : component.layerId
          ? { id: component.layerId, name: component.layerId, key: null }
          : null,
    })),
  };
}

function toDependency(node: DependencyNode): {
  id: string;
  name: string;
  kind: string | null;
} {
  return {
    id: node.id,
    name: node.name,
    kind: node.kind ?? null,
  };
}

function toReference(node: ReferenceNode): ModelReferenceDto {
  return { id: node.id, name: node.name, key: node.key ?? null };
}

function toReferenceOrNull(
  node: ReferenceNode | null | undefined,
): ModelReferenceDto | null {
  return node ? toReference(node) : null;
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

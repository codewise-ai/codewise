import type { CreateBoundaryRequest, UpdateBoundaryRequest } from "../../model/vms/boundary";
import type { UpdateCapabilityRequest } from "../../model/vms/capability";
import type { UpdateComponentTypeRequest } from "../../model/vms/component-type";
import type {
  CreateCapabilityTypeRequest,
  CreateComponentTypeRequest,
  CreateLayerRequest,
  CreateModuleRequest,
  UpdateCapabilityTypeRequest,
  UpdateLayerRequest,
} from "../../model/vms/creation";
import type {
  CapabilitySlotRequest,
  PreviewSlotComponentRequest,
  UpdateCapabilitySlotRequest,
} from "../../model/vms/slot";
import type { UpdateTemplateRequest } from "../../model/vms/template";
import type {
  ArchitectureCatalogDto,
  ArchitectureModelDto,
  BoundaryBindingDetailsDto,
  BoundaryDetailsDto,
  CreateBoundaryBindingRequest,
  UpdateBoundaryBindingRequest,
  CapabilitySlotDetailsDto,
  CapabilityTypeCreationResultDto,
  ComponentPreviewDto,
  ComponentTypeDetailsDto,
  ComponentTypeCreationResultDto,
  LayerDetailsDto,
  ModuleCreationResultDto,
  TemplateAssetDto,
  TemplateWriteResultDto,
} from "../../model/dtos/architecture-design";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";

export interface ArchitectureDesignApis {
  getModel(): Promise<ArchitectureModelDto>;

  /** Creates a standalone architecture. */
  createArchitecture(architectureId: string, name: string): Promise<void>;
  /** Renames an architecture without changing its id. */
  updateArchitecture(architectureId: string, name: string): Promise<void>;
  /** Removes a module that has no components. */
  deleteModule(moduleId: string): Promise<void>;

  /** Removes an empty layer from an architecture. */
  deleteLayer(architectureId: string, layerId: string): Promise<void>;

  /** Removes a component type with no components and no derived types. */
  deleteComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<void>;

  /** Removes a boundary with no children and no dependents. */
  deleteBoundary(boundaryId: string): Promise<void>;

  /** Reads the standalone architectures: structure only, modules reference them by id. */
  getArchitectures(): Promise<ArchitectureCatalogDto[]>;
  getSpecification(key: string): Promise<SpecificationDto>;
  /** Replaces a model item specification (Markdown); concurrency stays in the adapter. */
  putSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void>;

  /** Reads the full component type read model; resolves null when it does not exist. */
  getComponentTypeDetails(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<ComponentTypeDetailsDto | null>;

  /** Reads the effective path template; resolves null when none exists. */
  getComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null>;

  /** Reads the effective content template; resolves null when none exists. */
  getComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null>;

  /** Reads the optional local sample guide; resolves null when none exists. */
  getComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null>;

  /** Renders a component type template with a slot's forced values; unforced placeholders are marked. */
  previewSlotComponent(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: PreviewSlotComponentRequest,
  ): Promise<ComponentPreviewDto>;

  /** Updates name/kind/base type; the declared placeholders travel unchanged. */
  updateComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: UpdateComponentTypeRequest,
  ): Promise<ComponentTypeDetailsDto>;

  /** Replaces the local path template; returns the new content hash. */
  setComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto>;

  /** Replaces (or creates) the local content template; returns the new content hash. */
  setComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto>;

  /** Replaces (or creates) the local plain-text sample guide; returns the hash. */
  setComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto>;

  /** Creates a layer with its basic info; returns the full layer read model. */
  createLayer(
    architectureId: string,
    input: CreateLayerRequest,
  ): Promise<LayerDetailsDto>;

  /** Updates a layer's name, kind and explicit dependencies. */
  updateLayer(
    architectureId: string,
    layerId: string,
    input: UpdateLayerRequest,
  ): Promise<void>;

  /** Creates a module with its basic info; children are added afterwards. */
  createModule(input: CreateModuleRequest): Promise<ModuleCreationResultDto>;

  /** Creates a capability type with its basic info; slots and capabilities follow. */
  createCapabilityType(
    architectureId: string,
    input: CreateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto>;

  /** Updates a capability type's name and cardinality. */
  updateCapabilityType(
    architectureId: string,
    capabilityTypeId: string,
    input: UpdateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto>;

  /** Declares a slot on a capability type. */
  createCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    input: CapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto>;

  /** Updates a slot's optional flag and required component type. */
  updateCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
    input: UpdateCapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto>;

  /** Removes an empty slot from a capability type. */
  deleteCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
  ): Promise<void>;

  /** Creates a component type; the type starts incomplete when it requires a template. */
  createComponentType(
    architectureId: string,
    input: CreateComponentTypeRequest,
  ): Promise<ComponentTypeCreationResultDto>;

  /** Reads one boundary read model; resolves null when it does not exist. */
  getBoundary(boundaryId: string): Promise<BoundaryDetailsDto | null>;

  /** Binds a workspace boundary into a module under a local id and name. */
  createBoundaryBinding(
    moduleId: string,
    input: CreateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto>;

  /** Updates a module boundary binding's local name or target. */
  updateBoundaryBinding(
    moduleId: string,
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto>;

  /** Removes a module boundary binding that no component uses. */
  deleteBoundaryBinding(moduleId: string, bindingId: string): Promise<void>;

  /** Creates a boundary; returns the full boundary read model. */
  createBoundary(input: CreateBoundaryRequest): Promise<BoundaryDetailsDto>;

  /** Updates a boundary's name/dependencies; returns the read model. */
  updateBoundary(
    boundaryId: string,
    input: UpdateBoundaryRequest,
  ): Promise<BoundaryDetailsDto>;

  /** Creates or updates a capability inside a capability type. */
  updateCapability(
    moduleId: string,
    capabilityTypeId: string,
    capabilityId: string,
    input: UpdateCapabilityRequest,
  ): Promise<void>;
}

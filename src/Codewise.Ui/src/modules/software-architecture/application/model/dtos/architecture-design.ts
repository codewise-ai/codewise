export interface ModelReferenceDto {
  id: string;
  name: string;
  key?: string | null;
}

export interface LayerDependencyDto {
  id: string;
  name: string;
  kind?: string | null;
}

export interface BoundaryBindingDetailsDto {
  moduleId: string;
  bindingId: string;
  name: string;
  targetBoundaryId: string;
}

export interface CreateBoundaryBindingRequest {
  bindingId: string;
  name: string;
  targetBoundaryId: string;
}

export interface UpdateBoundaryBindingRequest {
  newBindingId: string;
  name: string;
  targetBoundaryId: string;
}

export interface BoundaryBindingDto {
  id: string;
  name: string;
  key?: string | null;
  targetBoundaryId: string;
  target?: ModelReferenceDto | null;
}

export interface ComponentDto {
  id: string;
  name: string;
  key?: string | null;
  boundaryBinding?: BoundaryBindingDto | null;
  boundary: ModelReferenceDto;
  sourceFile?: {
    path: string;
    sha256?: string | null;
  } | null;
  placeholderValues: Array<{ id: string; sha256: string }>;
}

export interface PlaceholderFieldDto {
  id: string;
  name?: string | null;
  valueType: string;
  required?: boolean | null;
  many: boolean;
  fields: PlaceholderFieldDto[];
}

export interface PlaceholderDto {
  id: string;
  name: string;
  key?: string | null;
  valueType: string;
  many: boolean;
  fields: PlaceholderFieldDto[];
}

export interface ComponentTypeDto {
  id: string;
  name: string;
  key?: string | null;
  kind: string;
  isIncomplete: boolean;
  requiresTemplate: boolean;
  cardinality?: string | null;
  filePathTemplate?: string | null;
  baseComponentType?: ModelReferenceDto | null;
  placeholders: PlaceholderDto[];
  components: ComponentDto[];
}

export interface LayerDto {
  id: string;
  name: string;
  key?: string | null;
  kind?: string | null;
  dependencies: LayerDependencyDto[];
  componentTypes: ComponentTypeDto[];
}

export interface BoundaryDto {
  id: string;
  name: string;
  key?: string | null;
  parentBoundaryId?: string | null;
  dependencies: ModelReferenceDto[];
}

export interface CapabilitySlotDto {
  id: string;
  key?: string | null;
  optional: boolean;
  componentType: ModelReferenceDto;
  placeholderValues: Array<{ id: string; content: string }>;
}

export interface CapabilityComponentDto {
  slotId: string;
  componentId: string;
  layerId: string;
  boundaryId: string;
  component: ModelReferenceDto;
  slot: { id: string };
  layer?: ModelReferenceDto | null;
}

export interface CapabilityDto {
  id: string;
  name: string;
  key?: string | null;
  components: CapabilityComponentDto[];
}

export interface CapabilityTypeDto {
  id: string;
  name: string;
  key?: string | null;
  cardinality: string;
  slots: CapabilitySlotDto[];
  capabilities: CapabilityDto[];
}

export interface ModuleDto {
  id: string;
  name: string;
  key?: string | null;
  architectureId?: string | null;
  rootPath: string;
  boundaries: BoundaryBindingDto[];
  layers: LayerDto[];
  capabilityTypes: CapabilityTypeDto[];
}

export interface ArchitectureModelDto {
  modules: ModuleDto[];
  boundaries: BoundaryDto[];
}

/** A placeholder field as declared by a component type (backend `DeclaredField`). */
export interface DeclaredFieldDto {
  id: string;
  valueType: string;
  name?: string | null;
  required?: boolean | null;
  many: boolean;
  fields: DeclaredFieldDto[];
}

/** A placeholder as declared by a component type (backend `DeclaredPlaceholder`). */
export interface DeclaredPlaceholderDto {
  id: string;
  name: string;
  valueType: string;
  many: boolean;
  fields: DeclaredFieldDto[];
}

/** Full component type read model (`GET /api/component-types/{a}/{l}/{t}`). */
export interface ComponentTypeDetailsDto {
  architectureId: string;
  layerId: string;
  componentTypeId: string;
  name: string;
  kind: string;
  filePathTemplate: string | null;
  baseComponentTypeKey: string | null;
  placeholders: DeclaredPlaceholderDto[];
  effectivePlaceholders: DeclaredPlaceholderDto[];
  effectiveFilePathTemplate: string | null;
  componentCount: number;
  isIncomplete: boolean;
  requiresTemplate: boolean;
  cardinality: string;
  contentTemplateInheritedFrom: string | null;
  filePathTemplateInheritedFrom: string | null;
}

/** Rendered preview of a component type with a slot's forced placeholder values. */
export interface ComponentPreviewDto {
  isValid: boolean;
  content: string | null;
  relativePath: string | null;
  errors: string[];
  unusedPlaceholders: string[];
  unforcedPlaceholders: DeclaredPlaceholderDto[];
}

/** A rendered template asset together with its content hash. */
export interface TemplateAssetDto {
  content: string;
  sha256: string;
}

/** Write result of a template PUT: the new content hash. */
export interface TemplateWriteResultDto {
  sha256: string;
}

/** Full layer read model (`POST /api/layers` / `PUT /api/layers/{m}/{l}` response). */
export interface LayerDetailsDto {
  architectureId: string;
  architectureName: string;
  layerId: string;
  name: string;
  kind: string;
  dependencies: Array<{ id: string; name: string; kind: string | null }>;
  effectiveDependencies: Array<{
    id: string;
    name: string;
    kind: string | null;
  }>;
}

/** Full boundary read model (`GET/POST/PUT /api/boundaries/...` response). */
export interface BoundaryDetailsDto {
  boundaryId: string;
  name: string;
  parentBoundaryId: string | null;
  dependencies: Array<{ id: string; name: string }>;
  effectiveDependencies: Array<{ id: string; name: string }>;
}

/** Response of `POST /api/component-types`. */
export interface ComponentTypeCreationResultDto {
  architectureId: string;
  layerId: string;
  componentTypeId: string;
  name: string;
  kind: string;
  contentTemplate: TemplateAssetDto;
  isIncomplete: boolean;
}

/** Request and response models for `POST /api/modules`. */
export interface ModuleCreationResultDto {
  moduleId: string;
  name: string;
  rootPath: string;
}

export interface CapabilityTypeCreationResultDto {
  architectureId: string;
  capabilityTypeId: string;
  name: string;
  cardinality: string;
}

export interface CapabilitySlotDetailsDto {
  architectureId: string;
  capabilityTypeId: string;
  slotId: string;
  optional: boolean;
  componentTypeKey: string | null;
  placeholderValues: Record<string, string>;
}

export interface ArchitectureLayerDto {
  id: string;
  name: string;
  key?: string | null;
  kind: string;
  dependencies: LayerDependencyDto[];
  componentTypes: ComponentTypeDto[];
}

/** A standalone architecture: structure only, without the modules that use it. */
export interface ArchitectureCatalogDto {
  id: string;
  name: string;
  key?: string | null;
  layers: ArchitectureLayerDto[];
  capabilityTypes: ModelReferenceDto[];
}

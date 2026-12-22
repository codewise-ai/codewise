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
  BoundaryDetailsDto,
  BoundaryDto,
  CreateBoundaryBindingRequest,
  UpdateBoundaryBindingRequest,
  CapabilitySlotDetailsDto,
  CapabilityTypeCreationResultDto,
  CapabilityTypeDto,
  ComponentPreviewDto,
  ComponentTypeCreationResultDto,
  ComponentTypeDetailsDto,
  ComponentTypeDto,
  LayerDetailsDto,
  ModuleCreationResultDto,
  ModuleDto,
  TemplateAssetDto,
  TemplateWriteResultDto,
} from "../../application/model/dtos/architecture-design";
import { architectureDesignFixture } from "./fixtures/architecture-design";

/**
 * Offline adapter behind `VITE_USE_FIXTURES=true`. The fixture model is mutable so
 * component type edits survive navigation until the page is reloaded.
 */
export class InMemoryArchitectureDesignApis implements ArchitectureDesignApis {
  private readonly model = architectureDesignFixture;
  private readonly pathTemplates = new Map<string, string>();
  private readonly contentTemplates = new Map<string, string>();
  private readonly samples = new Map<string, string>();
  private readonly specifications = new Map<string, string>();
  private readonly createdArchitectures = new Map<string, string>();

  async getModel(): Promise<ArchitectureModelDto> {
    return this.model;
  }

  async createArchitecture(architectureId: string, name: string): Promise<void> {
    this.createdArchitectures.set(architectureId, name);
  }

  async updateArchitecture(architectureId: string, name: string): Promise<void> {
    if (this.createdArchitectures.has(architectureId)) {
      this.createdArchitectures.set(architectureId, name);
      return;
    }

    const module = this.model.modules.find(
      (item) => (item.architectureId ?? item.id) === architectureId,
    );
    if (!module) {
      throw new Error(`Architecture '${architectureId}' does not exist in the fixture model.`);
    }

    module.name = name;
  }

  async deleteModule(): Promise<void> {}

  async deleteLayer(): Promise<void> {}

  async deleteComponentType(): Promise<void> {}

  async deleteBoundary(): Promise<void> {}
  async getArchitectures(): Promise<ArchitectureCatalogDto[]> {
    const byArchitecture = new Map<string, ArchitectureCatalogDto>();

    for (const module of this.model.modules) {
      const architectureId = module.architectureId ?? module.id;
      if (byArchitecture.has(architectureId)) {
        continue;
      }

      byArchitecture.set(architectureId, {
        id: architectureId,
        name: module.name,
        key: `fixture/architectures/${architectureId}`,
        layers: module.layers.map((layer) => ({
          id: layer.id,
          name: layer.name,
          key: layer.key ?? null,
          kind: layer.kind ?? "regular",
          dependencies: layer.dependencies,
          componentTypes: layer.componentTypes.map((type) => ({
            ...type,
            key: type.key ?? null,
            placeholders: type.placeholders ?? [],
            components: type.components ?? [],
          })),
        })),
        capabilityTypes: module.capabilityTypes.map((type) => ({
          id: type.id,
          name: type.name,
          key: type.key ?? null,
        })),
      });
    }

    for (const [id, name] of this.createdArchitectures) {
      if (!byArchitecture.has(id)) {
        byArchitecture.set(id, { id, name, layers: [], capabilityTypes: [] });
      }
    }

    return Array.from(byArchitecture.values());
  }

  async getSpecification(key: string): Promise<SpecificationDto> {
    const name = key.split("/").at(-1) ?? key;

    return {
      key,
      content: this.specifications.get(key) ?? [
        `# ${name}`,
        "",
        "This is a fixture specification. It is served by the in-memory adapter",
        "when `VITE_USE_FIXTURES=true`.",
        "",
        "- The real specification is read from the Codewise host.",
      ].join("\n"),
    };
  }

  async putSpecification(
    key: string,
    update: UpdateSpecificationRequest,
  ): Promise<void> {
    this.specifications.set(key, update.content);
  }

  async getComponentTypeDetails(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<ComponentTypeDetailsDto | null> {
    const componentType = this.findComponentType(
      architectureId,
      layerId,
      componentTypeId,
    );
    if (!componentType) {
      return null;
    }

    return toDetails(this.model, architectureId, layerId, componentType);
  }

  async getComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    const componentType = this.findComponentType(
      architectureId,
      layerId,
      componentTypeId,
    );
    if (!componentType) {
      return null;
    }

    const content =
      this.pathTemplates.get(key(architectureId, layerId, componentTypeId)) ??
      componentType.filePathTemplate;
    if (!content) {
      return null;
    }

    return { content, sha256: fakeSha(content) };
  }

  async getComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    const key = `${architectureId}/${layerId}/${componentTypeId}`;
    const componentType = this.findComponentType(
      architectureId,
      layerId,
      componentTypeId,
    );
    if (!componentType) {
      return null;
    }

    const content =
      this.contentTemplates.get(key) ??
      [
        `{{ comment }}Fixture Scriban template for ${componentType.name}{{ end }}`,
        `// ${componentType.id}`,
        "",
      ].join("\n");

    return { content, sha256: fakeSha(content) };
  }

  async getComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): Promise<TemplateAssetDto | null> {
    if (!this.findComponentType(architectureId, layerId, componentTypeId)) {
      return null;
    }

    const content = this.samples.get(
      key(architectureId, layerId, componentTypeId),
    );
    return content === undefined
      ? null
      : { content, sha256: fakeSha(content) };
  }

  async previewSlotComponent(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: PreviewSlotComponentRequest,
  ): Promise<ComponentPreviewDto> {
    const componentType = this.findComponentType(
      architectureId,
      layerId,
      componentTypeId,
    );
    if (!componentType) {
      throw new Error(
        `Component type '${componentTypeId}' does not exist in the fixture model.`,
      );
    }

    const placeholders = componentType.placeholders ?? [];
    const unforced = placeholders.filter(
      (placeholder) => !(placeholder.id in input.placeholderValues),
    );
    const lines = placeholders.map((placeholder) =>
      placeholder.id in input.placeholderValues
        ? `// ${placeholder.id} = ${input.placeholderValues[placeholder.id].trim()}`
        : `// «${placeholder.id}» (not forced)`,
    );
    const content =
      lines.length > 0
        ? lines.join("\n")
        : `// ${componentType.name} preview`;

    return {
      isValid: true,
      content,
      relativePath: componentType.filePathTemplate ?? null,
      errors: [],
      unusedPlaceholders: [],
      unforcedPlaceholders: unforced.map((placeholder) => ({
        id: placeholder.id,
        name: placeholder.name,
        valueType: placeholder.valueType,
        many: placeholder.many,
        fields: (placeholder.fields ?? []).map((field) => ({
          id: field.id,
          valueType: field.valueType,
          name: field.name ?? null,
          required: field.required ?? true,
          many: field.many,
          fields: [],
        })),
      })),
    };
  }

  async updateComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: UpdateComponentTypeRequest,
  ): Promise<ComponentTypeDetailsDto> {
    const componentType = this.findComponentType(
      architectureId,
      layerId,
      componentTypeId,
    );
    if (!componentType) {
      throw new Error(
        `Component type '${componentTypeId}' does not exist in the fixture model.`,
      );
    }

    componentType.name = input.name;
    componentType.kind = input.kind;
    componentType.requiresTemplate = input.requiresTemplate;
    const content = this.contentTemplates.get(
      key(architectureId, layerId, componentTypeId),
    );
    componentType.isIncomplete = input.requiresTemplate
      ? !(content ?? "").trim()
      : false;
    return toDetails(this.model, architectureId, layerId, componentType);
  }

  async setComponentTypePathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    this.pathTemplates.set(
      key(architectureId, layerId, componentTypeId),
      update.content,
    );
    this.refreshPathTemplate(
      architectureId,
      layerId,
      componentTypeId,
      update.content,
    );

    return { sha256: fakeSha(update.content) };
  }

  async setComponentTypeContentTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    this.contentTemplates.set(
      key(architectureId, layerId, componentTypeId),
      update.content,
    );

    return { sha256: fakeSha(update.content) };
  }

  async setComponentTypeSample(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ): Promise<TemplateWriteResultDto> {
    if (!this.findComponentType(architectureId, layerId, componentTypeId)) {
      throw new Error(
        `Component type '${componentTypeId}' does not exist in the fixture model.`,
      );
    }

    this.samples.set(key(architectureId, layerId, componentTypeId), update.content);
    return { sha256: fakeSha(update.content) };
  }

  async createLayer(
    architectureId: string,
    input: CreateLayerRequest,
  ): Promise<LayerDetailsDto> {
    const module = this.findModule(architectureId);
    if (!module) {
      throw new Error(
        `Architecture '${architectureId}' does not exist in the fixture model.`,
      );
    }

    const layer = {
      id: input.layerId,
      name: input.name,
      key: `fixture/layer/${input.layerId}`,
      kind: input.kind,
      dependencies: [],
      componentTypes: [],
    };
    module.layers.push(layer);

    return {
      architectureId: module.architectureId ?? module.id,
      architectureName: module.name,
      layerId: input.layerId,
      name: input.name,
      kind: input.kind,
      dependencies: [],
      effectiveDependencies: [],
    };
  }

  async updateLayer(
    architectureId: string,
    layerId: string,
    input: UpdateLayerRequest,
  ): Promise<void> {
    const module = this.findModule(architectureId);
    const layer = module?.layers.find((item) => item.id === layerId);
    if (!module || !layer) {
      throw new Error(`Layer '${layerId}' does not exist in the fixture model.`);
    }

    layer.name = input.name;
    layer.kind = input.kind;
    layer.dependencies = input.dependencies.map((id) => {
      const dependency = module.layers.find((item) => item.id === id);
      return { id, name: dependency?.name ?? id, kind: dependency?.kind ?? null };
    });
  }

  async createModule(
    input: CreateModuleRequest,
  ): Promise<ModuleCreationResultDto> {
    if (this.model.modules.some((item) => item.id === input.moduleId)) {
      throw new Error(
        `Module '${input.moduleId}' already exists in the fixture model.`,
      );
    }

    this.model.modules.push({
      id: input.moduleId,
      name: input.name,
      key: `fixture/module/${input.moduleId}`,
      rootPath: input.rootPath?.trim() || ".",
      boundaries: [
        {
          id: "shared",
          name: "Shared",
          key: "fixture/binding/shared",
          targetBoundaryId: "shared",
        },
        {
          id: "composition",
          name: "Composition",
          key: "fixture/binding/composition",
          targetBoundaryId: "composition",
        },
      ],
      layers: [],
      capabilityTypes: [],
    });

    return {
      moduleId: input.moduleId,
      name: input.name,
      rootPath: input.rootPath?.trim() || ".",
    };
  }

  async createCapabilityType(
    architectureId: string,
    input: CreateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto> {
    const module = this.findModule(architectureId);
    if (!module) {
      throw new Error(
        `Architecture '${architectureId}' does not exist in the fixture model.`,
      );
    }

    if (
      module.capabilityTypes.some(
        (item) => item.id === input.capabilityTypeId,
      )
    ) {
      throw new Error(
        `Capability type '${input.capabilityTypeId}' already exists in the fixture model.`,
      );
    }

    module.capabilityTypes.push({
      id: input.capabilityTypeId,
      name: input.name,
      key: `fixture/capability-type/${input.capabilityTypeId}`,
      cardinality: input.cardinality,
      slots: [],
      capabilities: [],
    });

    return {
      architectureId: module.architectureId ?? module.id,
      capabilityTypeId: input.capabilityTypeId,
      name: input.name,
      cardinality: input.cardinality,
    };
  }

  async updateCapabilityType(
    architectureId: string,
    capabilityTypeId: string,
    input: UpdateCapabilityTypeRequest,
  ): Promise<CapabilityTypeCreationResultDto> {
    const { module, capabilityType } = this.requireCapabilityType(
      architectureId,
      capabilityTypeId,
    );
    capabilityType.name = input.name;
    capabilityType.cardinality = input.cardinality;

    return {
      architectureId: module.architectureId ?? module.id,
      capabilityTypeId,
      name: input.name,
      cardinality: input.cardinality,
    };
  }

  async createCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    input: CapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto> {
    const { module, capabilityType } = this.requireCapabilityType(
      architectureId,
      capabilityTypeId,
    );
    if (capabilityType.slots.some((slot) => slot.id === input.slotId)) {
      throw new Error(
        `Slot '${input.slotId}' already exists in the fixture model.`,
      );
    }

    const componentType = this.requireComponentType(
      module,
      input.componentTypeKey,
    );
    capabilityType.slots.push({
      id: input.slotId,
      key: `fixture/slot/${capabilityTypeId}/${input.slotId}`,
      optional: input.optional,
      componentType: {
        id: componentType.id,
        name: componentType.name,
        key: componentType.key ?? null,
      },
      placeholderValues: Object.entries(input.placeholderValues ?? {}).map(
        ([id, content]) => ({ id, content }),
      ),
    });

    return {
      architectureId: module.architectureId ?? module.id,
      capabilityTypeId,
      slotId: input.slotId,
      optional: input.optional,
      componentTypeKey: componentType.key ?? input.componentTypeKey,
      placeholderValues: input.placeholderValues ?? {},
    };
  }

  async updateCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
    input: UpdateCapabilitySlotRequest,
  ): Promise<CapabilitySlotDetailsDto> {
    const { module, capabilityType } = this.requireCapabilityType(
      architectureId,
      capabilityTypeId,
    );
    const slot = capabilityType.slots.find((item) => item.id === slotId);
    if (!slot) {
      throw new Error(`Slot '${slotId}' does not exist in the fixture model.`);
    }

    const componentType = this.requireComponentType(
      module,
      input.componentTypeKey,
    );
    slot.optional = input.optional;
    slot.componentType = {
      id: componentType.id,
      name: componentType.name,
      key: componentType.key ?? null,
    };
    slot.placeholderValues = Object.entries(input.placeholderValues ?? {}).map(
      ([id, content]) => ({ id, content }),
    );

    return {
      architectureId: module.architectureId ?? module.id,
      capabilityTypeId,
      slotId,
      optional: input.optional,
      componentTypeKey: componentType.key ?? input.componentTypeKey,
      placeholderValues: input.placeholderValues ?? {},
    };
  }

  async deleteCapabilitySlot(
    architectureId: string,
    capabilityTypeId: string,
    slotId: string,
  ): Promise<void> {
    const { capabilityType } = this.requireCapabilityType(
      architectureId,
      capabilityTypeId,
    );
    if (
      capabilityType.capabilities.some((item) =>
        item.components.some((component) => component.slotId === slotId),
      )
    ) {
      throw new Error(
        `Slot '${slotId}' is filled by a capability and cannot be removed.`,
      );
    }

    const index = capabilityType.slots.findIndex((item) => item.id === slotId);
    if (index < 0) {
      throw new Error(`Slot '${slotId}' does not exist in the fixture model.`);
    }

    capabilityType.slots.splice(index, 1);
  }

  async createComponentType(
    architectureId: string,
    input: CreateComponentTypeRequest,
  ): Promise<ComponentTypeCreationResultDto> {
    const module = this.findModule(architectureId);
    const layer = module?.layers.find((item) => item.id === input.layerId);
    if (!module || !layer) {
      throw new Error(
        `Layer '${input.layerId}' does not exist in the fixture model.`,
      );
    }

    const componentType = {
      id: input.componentTypeId,
      name: input.name,
      key: `fixture/type/${input.componentTypeId}`,
      kind: input.kind,
      isIncomplete: input.requiresTemplate,
      requiresTemplate: input.requiresTemplate,
      filePathTemplate: null,
      baseComponentType: null,
      placeholders: [],
      components: [],
    };
    layer.componentTypes.push(componentType);

    const resolvedArchitectureId = module.architectureId ?? module.id;
    const content = "// New fixture content template\n";
    this.contentTemplates.set(
      `${resolvedArchitectureId}/${input.layerId}/${input.componentTypeId}`,
      content,
    );

    return {
      architectureId: resolvedArchitectureId,
      layerId: input.layerId,
      componentTypeId: input.componentTypeId,
      name: input.name,
      kind: input.kind,
      contentTemplate: { content, sha256: fakeSha(content) },
      isIncomplete: input.requiresTemplate,
    };
  }

  async getBoundary(
    boundaryId: string,
  ): Promise<BoundaryDetailsDto | null> {
    const boundary = this.model.boundaries.find(
      (item) => item.id === boundaryId,
    );
    if (!boundary) {
      return null;
    }

    return toBoundaryDetails(boundary);
  }

  async createBoundaryBinding(
    moduleId: string,
    input: CreateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto> {
    const module = this.findModule(moduleId);
    if (!module) {
      throw new Error(`Module '${moduleId}' does not exist in the fixture model.`);
    }

    if (module.boundaries.some((item) => item.id === input.bindingId)) {
      throw new Error(`Boundary binding '${input.bindingId}' already exists.`);
    }

    if (
      module.boundaries.some(
        (item) => item.targetBoundaryId === input.targetBoundaryId,
      )
    ) {
      throw new Error(
        `Boundary '${input.targetBoundaryId}' is already bound in this module.`,
      );
    }

    const target = this.model.boundaries.find(
      (item) => item.id === input.targetBoundaryId,
    );
    if (!target) {
      throw new Error(
        `Boundary '${input.targetBoundaryId}' does not exist in the fixture model.`,
      );
    }

    const binding = {
      id: input.bindingId,
      name: input.name,
      key: `fixture/binding/${moduleId}/${input.bindingId}`,
      targetBoundaryId: target.id,
      target: { id: target.id, name: target.name, key: target.key ?? null },
    };
    module.boundaries.push(binding);
    return toBoundaryBindingDetails(moduleId, binding);
  }

  async updateBoundaryBinding(
    moduleId: string,
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ): Promise<BoundaryBindingDetailsDto> {
    const module = this.findModule(moduleId);
    const binding = module?.boundaries.find((item) => item.id === bindingId);
    if (!module || !binding) {
      throw new Error(`Boundary binding '${bindingId}' does not exist.`);
    }

    const implicit =
      binding.targetBoundaryId === "shared" ||
      binding.targetBoundaryId === "composition";
    if (implicit && binding.targetBoundaryId !== input.targetBoundaryId) {
      throw new Error(
        `Reserved boundary '${binding.targetBoundaryId}' cannot be retargeted.`,
      );
    }

    const newBindingId = input.newBindingId?.trim() || bindingId;
    if (newBindingId !== bindingId) {
      if (module.boundaries.some((item) => item.id === newBindingId)) {
        throw new Error(`Boundary binding '${newBindingId}' already exists.`);
      }

      if (newBindingId === "shared" || newBindingId === "composition") {
        throw new Error(
          `Reserved boundary binding id '${newBindingId}' cannot be used.`,
        );
      }
    }

    if (
      module.boundaries.some(
        (item) =>
          item !== binding &&
          item.targetBoundaryId === input.targetBoundaryId,
      )
    ) {
      throw new Error(
        `Boundary '${input.targetBoundaryId}' is already bound in this module.`,
      );
    }

    const target = this.model.boundaries.find(
      (item) => item.id === input.targetBoundaryId,
    );
    if (!target) {
      throw new Error(
        `Boundary '${input.targetBoundaryId}' does not exist in the fixture model.`,
      );
    }

    binding.id = newBindingId;
    binding.name = input.name;
    binding.key = `fixture/binding/${moduleId}/${newBindingId}`;
    binding.targetBoundaryId = target.id;
    binding.target = { id: target.id, name: target.name, key: target.key ?? null };
    return toBoundaryBindingDetails(moduleId, binding);
  }

  async deleteBoundaryBinding(
    moduleId: string,
    bindingId: string,
  ): Promise<void> {
    if (bindingId === "shared" || bindingId === "composition") {
      throw new Error(`Reserved boundary binding '${bindingId}' cannot be removed.`);
    }

    const module = this.findModule(moduleId);
    if (!module) {
      throw new Error(`Module '${moduleId}' does not exist in the fixture model.`);
    }

    const inUse = module.layers.some((layer) =>
      layer.componentTypes.some((type) =>
        type.components.some(
          (component) => component.boundaryBinding?.id === bindingId,
        ),
      ),
    );
    if (inUse) {
      throw new Error(`Boundary binding '${bindingId}' is used by a component.`);
    }

    module.boundaries = module.boundaries.filter(
      (item) => item.id !== bindingId,
    );
  }

  async createBoundary(
    input: CreateBoundaryRequest,
  ): Promise<BoundaryDetailsDto> {
    const boundary = {
      id: input.boundaryId,
      name: input.name,
      key: `fixture/boundary/${input.boundaryId}`,
      parentBoundaryId: input.parentBoundaryId,
      dependencies: [],
    };
    this.model.boundaries.push(boundary);

    return toBoundaryDetails(boundary);
  }

  async updateBoundary(
    boundaryId: string,
    input: UpdateBoundaryRequest,
  ): Promise<BoundaryDetailsDto> {
    const boundary = this.model.boundaries.find(
      (item) => item.id === boundaryId,
    );
    if (!boundary) {
      throw new Error(
        `Boundary '${boundaryId}' does not exist in the fixture model.`,
      );
    }

    boundary.name = input.name;
    boundary.parentBoundaryId = input.parentBoundaryId ?? null;
    boundary.dependencies = (input.dependencies ?? []).map((id) => ({
      id,
      name: id,
      key: null,
    }));

    return toBoundaryDetails(boundary);
  }

  async updateCapability(
    moduleId: string,
    capabilityTypeId: string,
    capabilityId: string,
    input: UpdateCapabilityRequest,
  ): Promise<void> {
    const module = this.model.modules.find((item) => item.id === moduleId);
    const capabilityType = module?.capabilityTypes.find(
      (item) => item.id === capabilityTypeId,
    );
    if (!module || !capabilityType) {
      throw new Error(
        `Capability type '${capabilityTypeId}' does not exist in the fixture model.`,
      );
    }

    const existing = capabilityType.capabilities.find(
      (item) => item.id === capabilityId,
    );
    const components = input.components.map((component) => ({
      slotId: component.slotId,
      componentId: component.componentId,
      layerId: component.layerId,
      boundaryId: component.boundaryId,
      component: {
        id: component.componentId,
        name: component.componentId,
        key: null,
      },
      slot: { id: component.slotId },
      layer: {
        id: component.layerId,
        name: component.layerId,
        key: null,
      },
    }));

    if (existing) {
      existing.name = input.name;
      existing.components = components;
      return;
    }

    capabilityType.capabilities.push({
      id: capabilityId,
      name: input.name,
      key: `fixture/capability/${capabilityId}`,
      components,
    });
  }

  private requireCapabilityType(
    architectureId: string,
    capabilityTypeId: string,
  ): { module: ModuleDto; capabilityType: CapabilityTypeDto } {
    const module = this.findModule(architectureId);
    if (!module) {
      throw new Error(
        `Architecture '${architectureId}' does not exist in the fixture model.`,
      );
    }

    const capabilityType = module.capabilityTypes.find(
      (item) => item.id === capabilityTypeId,
    );
    if (!capabilityType) {
      throw new Error(
        `Capability type '${capabilityTypeId}' does not exist in the fixture model.`,
      );
    }

    return { module, capabilityType };
  }

  private requireComponentType(
    module: ModuleDto,
    componentTypeKey: string | null,
  ): ComponentTypeDto {
    const parts = (componentTypeKey ?? "").split("/");
    const componentType =
      parts.length === 3
        ? module.layers
            .find((layer) => layer.id === parts[1])
            ?.componentTypes.find((item) => item.id === parts[2])
        : undefined;

    if (!componentType) {
      throw new Error(
        `Component type '${componentTypeKey ?? ""}' does not exist in the fixture model.`,
      );
    }

    return componentType;
  }

  private refreshPathTemplate(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    filePathTemplate: string,
  ) {
    const module = this.findModule(architectureId);
    const layer = module?.layers.find((item) => item.id === layerId);
    const componentType = layer?.componentTypes.find(
      (item) => item.id === componentTypeId,
    );
    if (componentType) {
      componentType.filePathTemplate = filePathTemplate;
    }
  }

  private findModule(ownerId: string): ModuleDto | undefined {
    return (
      this.model.modules.find((item) => item.id === ownerId) ??
      this.model.modules.find(
        (item) => (item.architectureId ?? item.id) === ownerId,
      )
    );
  }

  private findComponentType(
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ): ComponentTypeDto | null {
    const module = this.findModule(architectureId);
    const layer = module?.layers.find((item) => item.id === layerId);
    return (
      layer?.componentTypes.find((item) => item.id === componentTypeId) ?? null
    );
  }
}

function key(
  architectureId: string,
  layerId: string,
  componentTypeId: string,
) {
  return `${architectureId}/${layerId}/${componentTypeId}`;
}

function toDetails(
  _model: ArchitectureModelDto,
  architectureId: string,
  layerId: string,
  componentType: ComponentTypeDto,
): ComponentTypeDetailsDto {
  return {
    architectureId,
    layerId,
    componentTypeId: componentType.id,
    name: componentType.name,
    kind: componentType.kind,
    filePathTemplate: componentType.filePathTemplate ?? null,
    baseComponentTypeKey: componentType.baseComponentType?.key ?? null,
    placeholders: [],
    effectivePlaceholders: [],
    effectiveFilePathTemplate: componentType.filePathTemplate ?? null,
    componentCount: componentType.components.length,
    isIncomplete: componentType.isIncomplete,
    requiresTemplate: componentType.requiresTemplate,
    cardinality: componentType.cardinality ?? "many",
    contentTemplateInheritedFrom: null,
    filePathTemplateInheritedFrom: null,
  };
}

function toBoundaryBindingDetails(
  moduleId: string,
  binding: BoundaryBindingDto,
): BoundaryBindingDetailsDto {
  return {
    moduleId,
    bindingId: binding.id,
    name: binding.name,
    targetBoundaryId: binding.targetBoundaryId,
  };
}

function toBoundaryDetails(boundary: BoundaryDto): BoundaryDetailsDto {
  return {
    boundaryId: boundary.id,
    name: boundary.name,
    parentBoundaryId: boundary.parentBoundaryId ?? null,
    dependencies: boundary.dependencies.map((dependency) => ({
      id: dependency.id,
      name: dependency.name,
    })),
    effectiveDependencies: boundary.dependencies.map((dependency) => ({
      id: dependency.id,
      name: dependency.name,
    })),
  };
}

function fakeSha(content: string): string {
  let hash = 0;
  for (let index = 0; index < content.length; index += 1) {
    hash = (hash * 31 + content.charCodeAt(index)) >>> 0;
  }

  return hash.toString(16).padStart(8, "0").repeat(4).toUpperCase();
}

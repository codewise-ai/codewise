import { createStore, type StoreApi } from "zustand/vanilla";

import {
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";
import type { ArchitectureDesignApis } from "../abstractions/api/architecture-design-apis";
import type { CreateBoundaryRequest, UpdateBoundaryRequest } from "../model/vms/boundary";
import type { UpdateCapabilityRequest } from "../model/vms/capability";
import type { UpdateComponentTypeRequest } from "../model/vms/component-type";
import type {
  CreateCapabilityTypeRequest,
  CreateComponentTypeRequest,
  CreateLayerRequest,
  CreateModuleRequest,
  UpdateCapabilityTypeRequest,
  UpdateLayerRequest,
} from "../model/vms/creation";
import type {
  CapabilitySlotRequest,
  PreviewSlotComponentRequest,
  UpdateCapabilitySlotRequest,
} from "../model/vms/slot";
import type {
  ArchitectureCatalogDto,
  ArchitectureModelDto,
  BoundaryDetailsDto,
  CreateBoundaryBindingRequest,
  UpdateBoundaryBindingRequest,
  CapabilitySlotDetailsDto,
  CapabilityTypeCreationResultDto,
  ComponentPreviewDto,
  ComponentTypeCreationResultDto,
  ComponentTypeDetailsDto,
  LayerDetailsDto,
  ModuleCreationResultDto,
  TemplateAssetDto,
} from "../model/dtos/architecture-design";
import type { UpdateTemplateRequest } from "../model/vms/template";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { componentTypeCacheId } from "../services/cache-ids";

/** The module that owns a route id, whether the caller passes a module or an architecture id. */
function findOwnerModule(
  state: ArchitectureDesignStore,
  ownerId: string,
): ArchitectureModelDto["modules"][number] | undefined {
  return (
    state.model?.modules.find((module) => module.id === ownerId) ??
    state.model?.modules.find(
      (module) => (module.architectureId ?? module.id) === ownerId,
    )
  );
}

/** Architecture-scoped APIs receive the architecture id, never the module id. */
function architectureIdFor(
  state: ArchitectureDesignStore,
  ownerId: string,
): string {
  const module = findOwnerModule(state, ownerId);
  return module?.architectureId ?? module?.id ?? ownerId;
}

/** Module-scoped APIs (components, capabilities) receive the module id. */
function moduleIdFor(state: ArchitectureDesignStore, ownerId: string): string {
  return findOwnerModule(state, ownerId)?.id ?? ownerId;
}

export interface ArchitectureDesignStore {
  model: ArchitectureModelDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;

  architectures: ArchitectureCatalogDto[] | null;
  architecturesLoading: boolean;
  architecturesErrors: ApplicationError[] | null;
  loadArchitectures: () => Promise<void>;

  specifications: Record<string, SpecificationDto | null>;
  specificationLoadingKey: string | null;
  specificationErrors: Record<string, ApplicationError[]>;
  specificationSaveErrors: Record<string, ApplicationError[]>;

  componentTypeDetails: Record<string, ComponentTypeDetailsDto | null>;
  componentTypeDetailsLoadingKey: string | null;
  componentTypeDetailsErrors: Record<string, ApplicationError[]>;

  boundaryDetails: Record<string, BoundaryDetailsDto | null>;
  boundaryDetailsLoadingKey: string | null;
  boundaryDetailsErrors: Record<string, ApplicationError[]>;
  boundarySaveErrors: Record<string, ApplicationError[]>;
  capabilitySaveErrors: Record<string, ApplicationError[]>;
  slotSaveErrors: Record<string, ApplicationError[]>;
  creationErrors: Record<string, ApplicationError[]>;

  slotPreview: ComponentPreviewDto | null;
  slotPreviewLoading: boolean;
  slotPreviewErrors: ApplicationError[] | null;
  previewSlotComponent: (
    architectureId: string,
    layerId: string,
    componentTypeId: string,
    input: PreviewSlotComponentRequest,
  ) => Promise<void>;
  clearSlotPreview: () => void;

  pathTemplates: Record<string, TemplateAssetDto | null>;
  contentTemplates: Record<string, TemplateAssetDto | null>;
  samples: Record<string, TemplateAssetDto | null>;
  templatesLoadingKey: string | null;
  templateErrors: Record<string, ApplicationError[]>;
  templateSaveErrors: Record<string, ApplicationError[]>;
  sampleLoadingKey: string | null;
  sampleErrors: Record<string, ApplicationError[]>;
  sampleSaveErrors: Record<string, ApplicationError[]>;
  metadataSaveErrors: Record<string, ApplicationError[]>;

  load: () => Promise<void>;
  loadSpecification: (key: string) => Promise<void>;
  saveSpecification: (
    key: string,
    update: UpdateSpecificationRequest,
  ) => Promise<boolean>;
  loadComponentTypeDetails: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<void>;
  reloadComponentTypeDetails: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<void>;
  updateComponentType: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    input: UpdateComponentTypeRequest,
  ) => Promise<boolean>;
  loadPathTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<void>;
  loadContentTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<void>;
  savePathTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ) => Promise<boolean>;
  saveContentTemplate: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ) => Promise<boolean>;
  loadSample: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<void>;
  saveSample: (
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    update: UpdateTemplateRequest,
  ) => Promise<boolean>;
  createLayer: (
    ownerId: string,
    input: CreateLayerRequest,
  ) => Promise<LayerDetailsDto | null>;
  updateLayer: (
    architectureId: string,
    layerId: string,
    input: UpdateLayerRequest,
  ) => Promise<boolean>;
  createModule: (
    input: CreateModuleRequest,
  ) => Promise<ModuleCreationResultDto | null>;
  createArchitecture: (
    architectureId: string,
    name: string,
  ) => Promise<boolean>;
  renameArchitecture: (
    architectureId: string,
    name: string,
  ) => Promise<boolean>;
  deleteModule: (moduleId: string) => Promise<boolean>;
  deleteLayer: (architectureId: string, layerId: string) => Promise<boolean>;
  deleteComponentType: (
    architectureId: string,
    layerId: string,
    componentTypeId: string,
  ) => Promise<boolean>;
  deleteBoundary: (boundaryId: string) => Promise<boolean>;
  createCapabilityType: (
    moduleId: string,
    input: CreateCapabilityTypeRequest,
  ) => Promise<CapabilityTypeCreationResultDto | null>;
  updateCapabilityType: (
    moduleId: string,
    capabilityTypeId: string,
    input: UpdateCapabilityTypeRequest,
  ) => Promise<boolean>;
  createCapabilitySlot: (
    moduleId: string,
    capabilityTypeId: string,
    input: CapabilitySlotRequest,
  ) => Promise<CapabilitySlotDetailsDto | null>;
  updateCapabilitySlot: (
    moduleId: string,
    capabilityTypeId: string,
    slotId: string,
    input: UpdateCapabilitySlotRequest,
  ) => Promise<boolean>;
  deleteCapabilitySlot: (
    moduleId: string,
    capabilityTypeId: string,
    slotId: string,
  ) => Promise<boolean>;
  createComponentType: (
    moduleId: string,
    input: CreateComponentTypeRequest,
  ) => Promise<ComponentTypeCreationResultDto | null>;
  loadBoundaryDetails: (boundaryId: string) => Promise<void>;
  bindBoundary: (
    moduleId: string,
    input: CreateBoundaryBindingRequest,
  ) => Promise<boolean>;
  updateBoundaryBinding: (
    moduleId: string,
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ) => Promise<boolean>;
  unbindBoundary: (moduleId: string, bindingId: string) => Promise<boolean>;
  createBoundary: (
    input: CreateBoundaryRequest,
  ) => Promise<BoundaryDetailsDto | null>;
  updateBoundary: (
    boundaryId: string,
    input: UpdateBoundaryRequest,
  ) => Promise<boolean>;
  updateCapability: (
    moduleId: string,
    capabilityTypeId: string,
    capabilityId: string,
    input: UpdateCapabilityRequest,
  ) => Promise<boolean>;
  clearErrors: () => void;
}

export function createArchitectureDesignStore(
  apis: ArchitectureDesignApis,
): StoreApi<ArchitectureDesignStore> {
  const store = createStore<ArchitectureDesignStore>((set, get) => ({
    model: null,
    loading: false,
    errors: null,

    architectures: null,
    architecturesLoading: false,
    architecturesErrors: null,

    loadArchitectures: async () => {
      set({ architecturesLoading: true, architecturesErrors: null });

      try {
        const architectures = await apis.getArchitectures();
        set({ architectures, architecturesLoading: false });
      } catch (error) {
        set({
          architecturesErrors: toApplicationErrors(error),
          architecturesLoading: false,
        });
      }
    },

    specifications: {},
    specificationLoadingKey: null,
    specificationErrors: {},
    specificationSaveErrors: {},

    componentTypeDetails: {},
    componentTypeDetailsLoadingKey: null,
    componentTypeDetailsErrors: {},

    boundaryDetails: {},
    boundaryDetailsLoadingKey: null,
    boundaryDetailsErrors: {},
    boundarySaveErrors: {},
    capabilitySaveErrors: {},
    slotSaveErrors: {},
    creationErrors: {},

    slotPreview: null,
    slotPreviewLoading: false,
    slotPreviewErrors: null,

    pathTemplates: {},
    contentTemplates: {},
    samples: {},
    templatesLoadingKey: null,
    templateErrors: {},
    templateSaveErrors: {},
    sampleLoadingKey: null,
    sampleErrors: {},
    sampleSaveErrors: {},
    metadataSaveErrors: {},

    load: async () => {
      set({ loading: true, errors: null });

      try {
        const model = await apis.getModel();
        set({ model, loading: false });
      } catch (error) {
        set({ errors: toApplicationErrors(error), loading: false });
      }
    },

    loadSpecification: async (key) => {
      if (key in get().specifications) {
        return;
      }

      set((state) => {
        const specificationErrors = { ...state.specificationErrors };
        delete specificationErrors[key];

        return {
          specificationLoadingKey: key,
          specificationErrors,
        };
      });

      try {
        const document = await apis.getSpecification(key);
        set((state) => ({
          specifications: { ...state.specifications, [key]: document },
          specificationLoadingKey: null,
        }));
      } catch (error) {
        set((state) => ({
          specificationErrors: {
            ...state.specificationErrors,
            [key]: toApplicationErrors(error),
          },
          specificationLoadingKey: null,
        }));
      }
    },

    saveSpecification: async (key, update) => {
      set((state) => ({
        specificationSaveErrors: dropKey(state.specificationSaveErrors, key),
      }));

      try {
        await apis.putSpecification(key, update);
        set((state) => ({
          specifications: {
            ...state.specifications,
            [key]: {
              key,
              content: update.content,
            },
          },
        }));
        return true;
      } catch (error) {
        set((state) => ({
          specificationSaveErrors: {
            ...state.specificationSaveErrors,
            [key]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    loadComponentTypeDetails: async (moduleId, layerId, componentTypeId) => {
      const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
      if (id in get().componentTypeDetails) {
        return;
      }

      set((state) => {
        const componentTypeDetailsErrors = {
          ...state.componentTypeDetailsErrors,
        };
        delete componentTypeDetailsErrors[id];

        return {
          componentTypeDetailsLoadingKey: id,
          componentTypeDetailsErrors,
        };
      });

      try {
        const details = await apis.getComponentTypeDetails(
          architectureIdFor(get(), moduleId),
          layerId,
          componentTypeId,
        );
        set((state) => ({
          componentTypeDetails: { ...state.componentTypeDetails, [id]: details },
          componentTypeDetailsLoadingKey: null,
        }));
      } catch (error) {
        set((state) => ({
          componentTypeDetailsErrors: {
            ...state.componentTypeDetailsErrors,
            [id]: toApplicationErrors(error),
          },
          componentTypeDetailsLoadingKey: null,
        }));
      }
    },

    updateComponentType: async (moduleId, layerId, componentTypeId, input) => {
      const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
      set((state) => ({
        metadataSaveErrors: dropKey(state.metadataSaveErrors, id),
      }));

      try {
        const details = await apis.updateComponentType(
          architectureIdFor(get(), moduleId),
          layerId,
          componentTypeId,
          input,
        );
        set((state) => ({
          componentTypeDetails: { ...state.componentTypeDetails, [id]: details },
        }));

        // The GraphQL read model still holds the old name/kind; refresh it quietly.
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          metadataSaveErrors: {
            ...state.metadataSaveErrors,
            [id]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    reloadComponentTypeDetails: async (moduleId, layerId, componentTypeId) => {
      const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
      set({ componentTypeDetailsLoadingKey: id });

      try {
        const details = await apis.getComponentTypeDetails(
          architectureIdFor(get(), moduleId),
          layerId,
          componentTypeId,
        );
        set((state) => ({
          componentTypeDetails: { ...state.componentTypeDetails, [id]: details },
          componentTypeDetailsLoadingKey: null,
        }));
      } catch (error) {
        set((state) => ({
          componentTypeDetailsErrors: {
            ...state.componentTypeDetailsErrors,
            [id]: toApplicationErrors(error),
          },
          componentTypeDetailsLoadingKey: null,
        }));
      }
    },

    loadPathTemplate: async (moduleId, layerId, componentTypeId) => {      await readTemplate(apis, set, get, moduleId, layerId, componentTypeId, "path");
    },

    loadContentTemplate: async (moduleId, layerId, componentTypeId) => {
      await readTemplate(
        apis,
        set,
        get,
        moduleId,
        layerId,
        componentTypeId,
        "content",
      );
    },

    savePathTemplate: async (moduleId, layerId, componentTypeId, update) =>
      writeTemplate(
        apis,
        set,
        get,
        moduleId,
        layerId,
        componentTypeId,
        "path",
        update,
      ),

    saveContentTemplate: async (moduleId, layerId, componentTypeId, update) =>
      writeTemplate(
        apis,
        set,
        get,
        moduleId,
        layerId,
        componentTypeId,
        "content",
        update,
      ),

    loadSample: async (moduleId, layerId, componentTypeId) => {
      const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
      if (id in get().samples) {
        return;
      }

      set((state) => ({
        sampleLoadingKey: id,
        sampleErrors: dropKey(state.sampleErrors, id),
      }));

      try {
        const asset = await apis.getComponentTypeSample(
          architectureIdFor(get(), moduleId),
          layerId,
          componentTypeId,
        );
        set((state) => ({
          samples: { ...state.samples, [id]: asset },
          sampleLoadingKey: null,
        }));
      } catch (error) {
        set((state) => ({
          sampleErrors: {
            ...state.sampleErrors,
            [id]: toApplicationErrors(error),
          },
          sampleLoadingKey: null,
        }));
      }
    },

    saveSample: async (moduleId, layerId, componentTypeId, update) => {
      const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
      set((state) => ({
        sampleSaveErrors: dropKey(state.sampleSaveErrors, id),
      }));

      try {
        const result = await apis.setComponentTypeSample(
          architectureIdFor(get(), moduleId),
          layerId,
          componentTypeId,
          update,
        );
        set((state) => ({
          samples: {
            ...state.samples,
            [id]: { content: update.content, sha256: result.sha256 },
          },
        }));
        return true;
      } catch (error) {
        set((state) => ({
          sampleSaveErrors: {
            ...state.sampleSaveErrors,
            [id]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    createLayer: async (ownerId, input) => {
      const scope = `layer/${ownerId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        const layer = await apis.createLayer(
          architectureIdFor(get(), ownerId),
          input,
        );
        void get().loadArchitectures();
        void get().load();
        return layer;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    updateLayer: async (architectureId, layerId, input) => {
      const scope = `layer/${architectureId}/${layerId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        await apis.updateLayer(architectureId, layerId, input);
        void get().loadArchitectures();
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    deleteModule: async (moduleId) => {
      try {
        await apis.deleteModule(moduleId);
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, delete: toApplicationErrors(error) },
        }));
        return false;
      }
    },

    deleteLayer: async (architectureId, layerId) => {
      const scope = `layer/${architectureId}/${layerId}`;
      try {
        await apis.deleteLayer(architectureId, layerId);
        await get().loadArchitectures();
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, [scope]: toApplicationErrors(error) },
        }));
        return false;
      }
    },

    deleteComponentType: async (architectureId, layerId, componentTypeId) => {
      try {
        await apis.deleteComponentType(architectureId, layerId, componentTypeId);
        await get().load();
        await get().loadArchitectures();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, delete: toApplicationErrors(error) },
        }));
        return false;
      }
    },

    deleteBoundary: async (boundaryId) => {
      try {
        await apis.deleteBoundary(boundaryId);
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, delete: toApplicationErrors(error) },
        }));
        return false;
      }
    },
    createArchitecture: async (architectureId, name) => {
      const scope = "architecture";
      set((state) => ({ creationErrors: dropKey(state.creationErrors, scope) }));
      try {
        await apis.createArchitecture(architectureId, name);
        await get().loadArchitectures();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, [scope]: toApplicationErrors(error) },
        }));
        return false;
      }
    },

    renameArchitecture: async (architectureId, name) => {
      const scope = `architecture/${architectureId}`;
      set((state) => ({ creationErrors: dropKey(state.creationErrors, scope) }));
      try {
        await apis.updateArchitecture(architectureId, name);
        await get().loadArchitectures();
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: { ...state.creationErrors, [scope]: toApplicationErrors(error) },
        }));
        return false;
      }
    },

    createModule: async (input) => {
      const scope = "module";
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        const module = await apis.createModule(input);
        // Await the shared read model so the module detail page resolves immediately.
        await get().load();
        return module;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    createCapabilityType: async (moduleId, input) => {
      const scope = `capabilityType/${moduleId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        const capabilityType = await apis.createCapabilityType(
          architectureIdFor(get(), moduleId),
          input,
        );
        // Await the shared read model so the capability-type page resolves immediately.
        await get().load();
        return capabilityType;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    updateCapabilityType: async (moduleId, capabilityTypeId, input) => {
      const scope = `capabilityType/${moduleId}/${capabilityTypeId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        await apis.updateCapabilityType(
          architectureIdFor(get(), moduleId),
          capabilityTypeId,
          input,
        );
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    createCapabilitySlot: async (moduleId, capabilityTypeId, input) => {
      const scope = `${moduleId}/${capabilityTypeId}`;
      set((state) => ({
        slotSaveErrors: dropKey(state.slotSaveErrors, scope),
      }));

      try {
        const slot = await apis.createCapabilitySlot(
          architectureIdFor(get(), moduleId),
          capabilityTypeId,
          input,
        );
        await get().load();
        return slot;
      } catch (error) {
        set((state) => ({
          slotSaveErrors: {
            ...state.slotSaveErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    updateCapabilitySlot: async (moduleId, capabilityTypeId, slotId, input) => {
      const scope = `${moduleId}/${capabilityTypeId}`;
      set((state) => ({
        slotSaveErrors: dropKey(state.slotSaveErrors, scope),
      }));

      try {
        await apis.updateCapabilitySlot(
          architectureIdFor(get(), moduleId),
          capabilityTypeId,
          slotId,
          input,
        );
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          slotSaveErrors: {
            ...state.slotSaveErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    deleteCapabilitySlot: async (moduleId, capabilityTypeId, slotId) => {
      const scope = `${moduleId}/${capabilityTypeId}`;
      set((state) => ({
        slotSaveErrors: dropKey(state.slotSaveErrors, scope),
      }));

      try {
        await apis.deleteCapabilitySlot(
          architectureIdFor(get(), moduleId),
          capabilityTypeId,
          slotId,
        );
        await get().load();
        return true;
      } catch (error) {
        set((state) => ({
          slotSaveErrors: {
            ...state.slotSaveErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    previewSlotComponent: async (
      architectureId,
      layerId,
      componentTypeId,
      input,
    ) => {
      set({
        slotPreview: null,
        slotPreviewLoading: true,
        slotPreviewErrors: null,
      });

      try {
        const preview = await apis.previewSlotComponent(
          architectureId,
          layerId,
          componentTypeId,
          input,
        );
        set({ slotPreview: preview, slotPreviewLoading: false });
      } catch (error) {
        set({
          slotPreview: null,
          slotPreviewLoading: false,
          slotPreviewErrors: toApplicationErrors(error),
        });
      }
    },

    clearSlotPreview: () =>
      set({
        slotPreview: null,
        slotPreviewLoading: false,
        slotPreviewErrors: null,
      }),

    createComponentType: async (moduleId, input) => {
      const scope = `componentType/${moduleId}/${input.layerId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        const result = await apis.createComponentType(
          architectureIdFor(get(), moduleId),
          input,
        );
        void get().load();
        return result;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    loadBoundaryDetails: async (boundaryId) => {
      if (boundaryId in get().boundaryDetails) {
        return;
      }

      set((state) => ({
        boundaryDetailsLoadingKey: boundaryId,
        boundaryDetailsErrors: dropKey(state.boundaryDetailsErrors, boundaryId),
      }));

      try {
        const details = await apis.getBoundary(boundaryId);
        set((state) => ({
          boundaryDetails: { ...state.boundaryDetails, [boundaryId]: details },
          boundaryDetailsLoadingKey: null,
        }));
      } catch (error) {
        set((state) => ({
          boundaryDetailsErrors: {
            ...state.boundaryDetailsErrors,
            [boundaryId]: toApplicationErrors(error),
          },
          boundaryDetailsLoadingKey: null,
        }));
      }
    },

    bindBoundary: async (moduleId, input) => {
      const scope = `binding/${moduleId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        await apis.createBoundaryBinding(moduleId, input);
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    updateBoundaryBinding: async (moduleId, bindingId, input) => {
      const scope = `binding/${moduleId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        await apis.updateBoundaryBinding(moduleId, bindingId, input);
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    unbindBoundary: async (moduleId, bindingId) => {
      const scope = `binding/${moduleId}`;
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        await apis.deleteBoundaryBinding(moduleId, bindingId);
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    createBoundary: async (input) => {
      const scope = "boundary";
      set((state) => ({
        creationErrors: dropKey(state.creationErrors, scope),
      }));

      try {
        const boundary = await apis.createBoundary(input);
        void get().load();
        return boundary;
      } catch (error) {
        set((state) => ({
          creationErrors: {
            ...state.creationErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return null;
      }
    },

    updateBoundary: async (boundaryId, input) => {
      set((state) => ({
        boundarySaveErrors: dropKey(state.boundarySaveErrors, boundaryId),
      }));

      try {
        const details = await apis.updateBoundary(boundaryId, input);
        set((state) => ({
          boundaryDetails: { ...state.boundaryDetails, [boundaryId]: details },
        }));
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          boundarySaveErrors: {
            ...state.boundarySaveErrors,
            [boundaryId]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    updateCapability: async (
      moduleId,
      capabilityTypeId,
      capabilityId,
      input,
    ) => {
      const scope = `${moduleId}/${capabilityTypeId}`;
      set((state) => ({
        capabilitySaveErrors: dropKey(state.capabilitySaveErrors, scope),
      }));

      try {
        await apis.updateCapability(
          moduleIdFor(get(), moduleId),
          capabilityTypeId,
          capabilityId,
          input,
        );
        // Capabilities live in the module graph; reload the shared read model.
        void get().load();
        return true;
      } catch (error) {
        set((state) => ({
          capabilitySaveErrors: {
            ...state.capabilitySaveErrors,
            [scope]: toApplicationErrors(error),
          },
        }));
        return false;
      }
    },

    clearErrors: () =>
      set({
        errors: null,
        specificationErrors: {},
        specificationSaveErrors: {},
        componentTypeDetailsErrors: {},
        boundaryDetailsErrors: {},
        boundarySaveErrors: {},
        capabilitySaveErrors: {},
        slotSaveErrors: {},
        creationErrors: {},
        slotPreview: null,
        slotPreviewLoading: false,
        slotPreviewErrors: null,
        templateErrors: {},
        templateSaveErrors: {},
        metadataSaveErrors: {},
      }),
  }));

  void store.getState().load();

  return store;
}

type TemplateKind = "path" | "content";

async function readTemplate(
  apis: ArchitectureDesignApis,
  set: (
    partial:
      | Partial<ArchitectureDesignStore>
      | ((state: ArchitectureDesignStore) => Partial<ArchitectureDesignStore>),
  ) => void,
  get: () => ArchitectureDesignStore,
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  kind: TemplateKind,
) {
  const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
  if (id in (kind === "path" ? get().pathTemplates : get().contentTemplates)) {
    return;
  }

  set((state) => ({
    templatesLoadingKey: id,
    templateErrors: dropKey(state.templateErrors, id),
  }));

  try {
    const architectureId = architectureIdFor(get(), moduleId);
    const asset =
      kind === "path"
        ? await apis.getComponentTypePathTemplate(
            architectureId,
            layerId,
            componentTypeId,
          )
        : await apis.getComponentTypeContentTemplate(
            architectureId,
            layerId,
            componentTypeId,
          );

    set((state) => ({
      ...(kind === "path"
        ? { pathTemplates: { ...state.pathTemplates, [id]: asset } }
        : { contentTemplates: { ...state.contentTemplates, [id]: asset } }),
      templatesLoadingKey: null,
    }));
  } catch (error) {
    set((state) => ({
      templateErrors: {
        ...state.templateErrors,
        [id]: toApplicationErrors(error),
      },
      templatesLoadingKey: null,
    }));
  }
}

async function writeTemplate(
  apis: ArchitectureDesignApis,
  set: (
    partial:
      | Partial<ArchitectureDesignStore>
      | ((state: ArchitectureDesignStore) => Partial<ArchitectureDesignStore>),
  ) => void,
  get: () => ArchitectureDesignStore,
  moduleId: string,
  layerId: string,
  componentTypeId: string,
  kind: TemplateKind,
  update: UpdateTemplateRequest,
): Promise<boolean> {
  const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
  set((state) => ({
    templateSaveErrors: dropKey(state.templateSaveErrors, id),
  }));

  try {
    const architectureId = architectureIdFor(get(), moduleId);
    const result =
      kind === "path"
        ? await apis.setComponentTypePathTemplate(
            architectureId,
            layerId,
            componentTypeId,
            update,
          )
        : await apis.setComponentTypeContentTemplate(
            architectureId,
            layerId,
            componentTypeId,
            update,
          );

    set((state) => ({
      ...(kind === "path"
        ? {
            pathTemplates: {
              ...state.pathTemplates,
              [id]: { content: update.content, sha256: result.sha256 },
            },
          }
        : {
            contentTemplates: {
              ...state.contentTemplates,
              [id]: { content: update.content, sha256: result.sha256 },
            },
          }),
    }));

    // A template write can flip the incomplete flag and template inheritance;
    // refresh both the read model and the cached details.
    void get().load();
    void get().reloadComponentTypeDetails(moduleId, layerId, componentTypeId);
    return true;
  } catch (error) {
    set((state) => ({
      templateSaveErrors: {
        ...state.templateSaveErrors,
        [id]: toApplicationErrors(error),
      },
    }));
    return false;
  }
}

function dropKey(
  errors: Record<string, ApplicationError[]>,
  key: string,
): Record<string, ApplicationError[]> {
  const next = { ...errors };
  delete next[key];
  return next;
}

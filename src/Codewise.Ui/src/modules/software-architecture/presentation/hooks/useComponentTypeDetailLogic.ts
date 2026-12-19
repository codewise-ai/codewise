import { useCallback, useEffect, useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import {
  UpdateComponentTypeContentTemplateSchema,
  UpdateComponentTypeGeneralSchema,
  UpdateComponentTypePathTemplateSchema,
  UpdateComponentTypePlaceholdersSchema,
  UpdateComponentTypeSampleSchema,
  type UpdateComponentTypeContentTemplateRequest,
  type UpdateComponentTypeGeneralRequest,
  type UpdateComponentTypePathTemplateRequest,
  type UpdateComponentTypePlaceholdersRequest,
  type UpdateComponentTypeSampleRequest,
} from "../../application/model/vms/component-type";
import type {
  DeclaredFieldDto,
} from "../../application/model/dtos/architecture-design";
import type { ComponentTypePlaceholderFieldVm } from "../../application/model/vms/component-type";
import type { ArchitectureDesignStore } from "../../application/stores/architecture-design-logic";
import { componentTypeCacheId } from "../../application/services/cache-ids";
import { architectureAsModule } from "../../application/services/architecture-as-module";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { usePagedListLogic } from "@/modules/shared/presentation/hooks/usePagedListLogic";

export type ComponentTypeTab =
  | "general"
  | "specification"
  | "path-template"
  | "content-template"
  | "sample"
  | "placeholders";

export function useComponentTypeDetailLogic(
  store: StoreApi<ArchitectureDesignStore>,
  moduleId: string,
  layerId: string,
  componentTypeId: string,
) {
  const state = useStore(store);
  const [tab, setTab] = useState<ComponentTypeTab>("general");

  const { loadArchitectures, architectures } = state;

  useEffect(() => {
    if (architectures === null) {
      void loadArchitectures();
    }
  }, [architectures, loadArchitectures]);

  const ownerModule =
    state.model?.modules.find(
      (item) => item.id === moduleId || item.architectureId === moduleId,
    ) ?? null;
  const architecture =
    architectures?.find((entry) => entry.id === moduleId) ?? null;
  // The Architecture area has no module; the catalog entry carries the same structure.
  const module = ownerModule ?? (architecture ? architectureAsModule(architecture) : null);
  const architectureScoped = ownerModule === null && architecture !== null;
  const layer = module?.layers.find((item) => item.id === layerId) ?? null;
  const componentType =
    layer?.componentTypes.find((item) => item.id === componentTypeId) ?? null;

  const id = componentTypeCacheId(moduleId, layerId, componentTypeId);
  const {
    loadComponentTypeDetails,
    loadPathTemplate,
    loadContentTemplate,
    loadSample,
    loadSpecification,
  } = state;

  useEffect(() => {
    setTab("general");
  }, [componentTypeId]);

  // The details drive every tab; fetch them as soon as the model knows the type.
  useEffect(() => {
    if (componentType && !(id in state.componentTypeDetails)) {
      void loadComponentTypeDetails(moduleId, layerId, componentTypeId);
    }
  }, [
    componentType,
    id,
    state.componentTypeDetails,
    loadComponentTypeDetails,
    moduleId,
    layerId,
    componentTypeId,
  ]);

  // Templates are small; preload them so the Completion panel stays accurate.
  useEffect(() => {
    if (componentType && !(id in state.pathTemplates)) {
      void loadPathTemplate(moduleId, layerId, componentTypeId);
    }
  }, [
    componentType,
    id,
    state.pathTemplates,
    loadPathTemplate,
    moduleId,
    layerId,
    componentTypeId,
  ]);

  useEffect(() => {
    if (componentType && !(id in state.contentTemplates)) {
      void loadContentTemplate(moduleId, layerId, componentTypeId);
    }
  }, [
    componentType,
    id,
    state.contentTemplates,
    loadContentTemplate,
    moduleId,
    layerId,
    componentTypeId,
  ]);

  // Samples are tiny plain-text guides; preload them so the tab opens instantly.
  useEffect(() => {
    if (componentType && !(id in state.samples)) {
      void loadSample(moduleId, layerId, componentTypeId);
    }
  }, [
    componentType,
    id,
    state.samples,
    loadSample,
    moduleId,
    layerId,
    componentTypeId,
  ]);

  useEffect(() => {
    if (tab === "specification" && componentType?.key) {
      void loadSpecification(componentType.key);
    }
  }, [tab, componentType?.key, loadSpecification]);

  const details = state.componentTypeDetails[id] ?? null;
  const detailsLoading =
    state.componentTypeDetailsLoadingKey === id && details === null;
  const detailsError = state.componentTypeDetailsErrors[id] ?? null;

  const specification = componentType?.key
    ? state.specifications[componentType.key]
    : undefined;
  const specificationLoading =
    componentType?.key !== undefined &&
    state.specificationLoadingKey === componentType.key;
  const specificationError = componentType?.key
    ? state.specificationErrors[componentType.key] ?? null
    : null;

  const [savingSpecification, setSavingSpecification] = useState(false);
  const specificationSaveError = componentType?.key
    ? state.specificationSaveErrors[componentType.key] ?? null
    : null;

  const saveSpecification = useCallback(
    async (input: UpdateSpecificationRequest) => {
      if (!componentType?.key) {
        return false;
      }

      setSavingSpecification(true);
      try {
        return await store.getState().saveSpecification(componentType.key, {
          content: input.content,
        });
      } finally {
        setSavingSpecification(false);
      }
    },
    [componentType?.key, store, state.specifications],
  );

  const pathTemplate = state.pathTemplates[id] ?? null;
  const contentTemplate = state.contentTemplates[id] ?? null;
  const sample = state.samples[id] ?? null;
  const templatesLoading = state.templatesLoadingKey === id;
  const templateError = state.templateErrors[id] ?? null;
  const sampleLoading = state.sampleLoadingKey === id;
  const sampleError = state.sampleErrors[id] ?? null;
  const sampleSaveError = state.sampleSaveErrors[id] ?? null;

  const [savingGeneral, setSavingGeneral] = useState(false);
  const [savingPathTemplate, setSavingPathTemplate] = useState(false);
  const [savingContentTemplate, setSavingContentTemplate] = useState(false);
  const [savingSample, setSavingSample] = useState(false);
  const [savingPlaceholders, setSavingPlaceholders] = useState(false);

  const saveGeneral = useCallback(
    async (input: UpdateComponentTypeGeneralRequest) => {
      if (!details) {
        return false;
      }

      setSavingGeneral(true);
      try {
        return await store
          .getState()
          .updateComponentType(moduleId, layerId, componentTypeId, {
            name: input.name,
            kind: input.kind,
            baseComponentTypeKey: details.baseComponentTypeKey,
            // The declared placeholders must travel unchanged: the PUT replaces them.
            placeholders: details.placeholders,
            requiresTemplate: input.requiresTemplate,
            cardinality: input.cardinality,
          });
      } finally {
        setSavingGeneral(false);
      }
    },
    [details, store, moduleId, layerId, componentTypeId],
  );

  const savePathTemplate = useCallback(
    async (input: UpdateComponentTypePathTemplateRequest) => {
      setSavingPathTemplate(true);
      try {
        return await store.getState().savePathTemplate(
          moduleId,
          layerId,
          componentTypeId,
          {
            content: input.content,
            expectedSha256: pathTemplate?.sha256 ?? null,
          },
        );
      } finally {
        setSavingPathTemplate(false);
      }
    },
    [store, moduleId, layerId, componentTypeId, pathTemplate],
  );

  const saveContentTemplate = useCallback(
    async (input: UpdateComponentTypeContentTemplateRequest) => {
      setSavingContentTemplate(true);
      try {
        return await store.getState().saveContentTemplate(
          moduleId,
          layerId,
          componentTypeId,
          {
            content: input.content,
            expectedSha256: contentTemplate?.sha256 ?? null,
          },
        );
      } finally {
        setSavingContentTemplate(false);
      }
    },
    [store, moduleId, layerId, componentTypeId, contentTemplate],
  );

  const saveSample = useCallback(
    async (input: UpdateComponentTypeSampleRequest) => {
      setSavingSample(true);
      try {
        return await store.getState().saveSample(
          moduleId,
          layerId,
          componentTypeId,
          {
            content: input.content,
            expectedSha256: sample?.sha256 ?? null,
          },
        );
      } finally {
        setSavingSample(false);
      }
    },
    [store, moduleId, layerId, componentTypeId, sample],
  );

  const saveError = useMemo(
    () =>
      state.metadataSaveErrors[id] ??
      state.templateSaveErrors[id] ??
      null,
    [state.metadataSaveErrors, state.templateSaveErrors, id],
  );

  const completion = useMemo(() => {
    const kindOk = details ? details.kind.trim().length > 0 : false;
    const pathOk = details
      ? (details.effectiveFilePathTemplate ?? "").trim().length > 0
      : false;
    const contentOk =
      details !== null && contentTemplate !== null
        ? contentTemplate.content.trim().length > 0
        : false;

    const items = [
      { id: "kind", label: "Kind", ok: kindOk },
      { id: "path-template", label: "Path template", ok: pathOk },
    ];
    if (details?.requiresTemplate) {
      items.push({ id: "content-template", label: "Content template", ok: contentOk });
    }

    return items;
  }, [details, contentTemplate]);

  const [editing, setEditing] = useState(false);

  useEffect(() => {
    setEditing(false);
  }, [componentTypeId]);

  const generalForm = useForm<UpdateComponentTypeGeneralRequest>({
    resolver: zodResolver(UpdateComponentTypeGeneralSchema),
    mode: "onChange",
    values: useMemo(
      () => (details ? { name: details.name, kind: details.kind, requiresTemplate: details.requiresTemplate, cardinality: (details.cardinality || "many") as UpdateComponentTypeGeneralRequest["cardinality"] } : undefined),
      [details],
    ),
  });

  const pathTemplateForm = useForm<UpdateComponentTypePathTemplateRequest>({
    resolver: zodResolver(UpdateComponentTypePathTemplateSchema),
    mode: "onChange",
    values: useMemo(
      () => ({ content: pathTemplate?.content ?? "" }),
      [pathTemplate],
    ),
  });

  const contentTemplateForm = useForm<UpdateComponentTypeContentTemplateRequest>({
    resolver: zodResolver(UpdateComponentTypeContentTemplateSchema),
    mode: "onChange",
    values: useMemo(
      () => ({ content: contentTemplate?.content ?? "" }),
      [contentTemplate],
    ),
  });

  const sampleForm = useForm<UpdateComponentTypeSampleRequest>({
    resolver: zodResolver(UpdateComponentTypeSampleSchema),
    mode: "onChange",
    values: useMemo(() => ({ content: sample?.content ?? "" }), [sample]),
  });

  const onGeneralSubmit = generalForm.handleSubmit(async (values) => {
    const saved = await saveGeneral(values);
    if (saved) {
      setEditing(false);
    }
  });
  const onPathTemplateSubmit = pathTemplateForm.handleSubmit((values) =>
    savePathTemplate(values),
  );
  const onContentTemplateSubmit =
    contentTemplateForm.handleSubmit((values) =>
      saveContentTemplate(values),
    );
  const onSampleSubmit = sampleForm.handleSubmit((values) =>
    saveSample(values),
  );

  // The Components panel is a paged, searchable list (Lexoria pattern).
  const componentsList = usePagedListLogic(
    componentType?.components ?? [],
  );

  const [editingPlaceholders, setEditingPlaceholders] = useState(false);

  useEffect(() => {
    setEditingPlaceholders(false);
  }, [componentTypeId]);

  const placeholdersForm = useForm<UpdateComponentTypePlaceholdersRequest>({
    resolver: zodResolver(UpdateComponentTypePlaceholdersSchema),
    mode: "onChange",
    values: useMemo(
      () => ({
        placeholders: (details?.placeholders ?? []).map((placeholder) => ({
          id: placeholder.id,
          name: placeholder.name,
          valueType: placeholder.valueType,
          many: placeholder.many,
          fields: toFieldVms(placeholder.fields),
        })),
      }),
      [details],
    ),
  });

  const savePlaceholders = useCallback(
    async (input: UpdateComponentTypePlaceholdersRequest) => {
      if (!details) {
        return false;
      }

      setSavingPlaceholders(true);
      try {
        return await store
          .getState()
          .updateComponentType(moduleId, layerId, componentTypeId, {
            name: details.name,
            kind: details.kind,
            baseComponentTypeKey: details.baseComponentTypeKey,
            requiresTemplate: details.requiresTemplate,
            cardinality: details.cardinality,
            placeholders: input.placeholders.map((placeholder) => ({
              id: placeholder.id,
              name: placeholder.name,
              valueType: placeholder.valueType,
              many: placeholder.many,
              fields: placeholder.fields.map(toFieldDto),
            })),
          });
      } finally {
        setSavingPlaceholders(false);
      }
    },
    [details, store, moduleId, layerId, componentTypeId],
  );

  const onPlaceholdersSubmit = placeholdersForm.handleSubmit(async (values) => {
    const saved = await savePlaceholders(values);
    if (saved) {
      setEditingPlaceholders(false);
    }
  });

  return {
    module,
    layer,
    componentType,
    details,
    detailsLoading,
    detailsError,
    specification,
    specificationLoading,
    specificationError,
    savingSpecification,
    specificationSaveError,
    saveSpecification,
    pathTemplate,
    contentTemplate,
    sample,
    templatesLoading,
    templateError,
    sampleLoading,
    sampleError,
    sampleSaveError,
    savingGeneral,
    savingPathTemplate,
    savingContentTemplate,
    savingSample,
    savingPlaceholders,
    saveError,
    completion,
    editing,
    setEditing,
    generalForm,
    pathTemplateForm,
    contentTemplateForm,
    sampleForm,
    onGeneralSubmit,
    onPathTemplateSubmit,
    onContentTemplateSubmit,
    onSampleSubmit,
    editingPlaceholders,
    setEditingPlaceholders,
    placeholdersForm,
    onPlaceholdersSubmit,
    componentsList,
    tab,
    setTab,
    architecture,
    architectureScoped,
    loading: state.loading,
    modelLoaded: state.model !== null || architectureScoped,
    errors: state.errors,
  };
}

function toFieldVms(
  fields: DeclaredFieldDto[] | undefined,
): ComponentTypePlaceholderFieldVm[] {
  return (fields ?? []).map((field) => ({
    id: field.id,
    valueType: field.valueType,
    name: field.name ?? null,
    required: field.required ?? true,
    many: field.many,
    fields: toFieldVms(field.fields),
  }));
}

function toFieldDto(
  field: ComponentTypePlaceholderFieldVm,
): DeclaredFieldDto {
  return {
    id: field.id,
    valueType: field.valueType,
    name: field.name || null,
    required: field.required,
    many: field.many,
    fields: field.fields.map(toFieldDto),
  };
}

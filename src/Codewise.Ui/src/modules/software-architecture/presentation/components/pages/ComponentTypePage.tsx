import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useComponentTypeDetailLogic } from "../../hooks/useComponentTypeDetailLogic";
import { ComponentTypeTemplate } from "../templates/ComponentTypeTemplate";

export function ComponentTypePage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId, architectureId = "", layerId = "", componentTypeId = "" } = useParams();
  const ownerId = moduleId ?? architectureId;
  const logic = useComponentTypeDetailLogic(
    store,
    ownerId,
    layerId,
    componentTypeId,
  );

  return (
    <ComponentTypeTemplate
      moduleId={ownerId}
      layerId={layerId}
      componentTypeId={componentTypeId}
      module={logic.module}
      layer={logic.layer}
      architecture={logic.architecture}
      architectureScoped={logic.architectureScoped}
      componentType={logic.componentType}
      details={logic.details}
      detailsLoading={logic.detailsLoading}
      detailsError={logic.detailsError}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationError={logic.specificationError}
      savingSpecification={logic.savingSpecification}
      specificationSaveError={logic.specificationSaveError}
      saveSpecification={logic.saveSpecification}
      pathTemplate={logic.pathTemplate}
      contentTemplate={logic.contentTemplate}
      sample={logic.sample}
      templatesLoading={logic.templatesLoading}
      templateError={logic.templateError}
      sampleLoading={logic.sampleLoading}
      sampleError={logic.sampleError}
      sampleSaveError={logic.sampleSaveError}
      savingGeneral={logic.savingGeneral}
      savingPathTemplate={logic.savingPathTemplate}
      savingContentTemplate={logic.savingContentTemplate}
      savingSample={logic.savingSample}
      savingPlaceholders={logic.savingPlaceholders}
      saveError={logic.saveError}
      completion={logic.completion}
      editing={logic.editing}
      setEditing={logic.setEditing}
      editingPlaceholders={logic.editingPlaceholders}
      setEditingPlaceholders={logic.setEditingPlaceholders}
      placeholdersForm={{
        register: logic.placeholdersForm.register,
        control: logic.placeholdersForm.control,
        errors: logic.placeholdersForm.formState.errors,
      }}
      onPlaceholdersSubmit={logic.onPlaceholdersSubmit}
      componentsList={{
        searchTerm: logic.componentsList.searchTerm,
        pagingOptions: logic.componentsList.pagingOptions,
        items: logic.componentsList.pageResult.items,
        totalItemsCount: logic.componentsList.pageResult.totalItemsCount,
        onSearchSubmit: logic.componentsList.setSearchTerm,
        onClear: () => logic.componentsList.setSearchTerm(""),
        onPageChange: logic.componentsList.onPageChange,
        onPageSizeChange: logic.componentsList.onPageSizeChange,
      }}
      generalForm={{
        register: logic.generalForm.register,
        handleSubmit: logic.generalForm.handleSubmit,
        errors: logic.generalForm.formState.errors,
      }}
      pathTemplateForm={{
        register: logic.pathTemplateForm.register,
        handleSubmit: logic.pathTemplateForm.handleSubmit,
        errors: logic.pathTemplateForm.formState.errors,
      }}
      contentTemplateForm={{
        register: logic.contentTemplateForm.register,
        handleSubmit: logic.contentTemplateForm.handleSubmit,
        errors: logic.contentTemplateForm.formState.errors,
      }}
      sampleForm={{
        register: logic.sampleForm.register,
        handleSubmit: logic.sampleForm.handleSubmit,
        errors: logic.sampleForm.formState.errors,
      }}
      onGeneralSubmit={logic.onGeneralSubmit}
      onPathTemplateSubmit={logic.onPathTemplateSubmit}
      onContentTemplateSubmit={logic.onContentTemplateSubmit}
      onSampleSubmit={logic.onSampleSubmit}
      tab={logic.tab}
      onTabChange={logic.setTab}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import type { DevelopmentStore } from "../../../application/stores/development-logic";
import { useComponentDetailLogic } from "../../hooks/useComponentDetailLogic";
import { ComponentDetailTemplate } from "../templates/ComponentDetailTemplate";

export function ComponentDetailPage({
  architectureStore,
  developmentStore,
}: {
  architectureStore: StoreApi<ArchitectureDesignStore>;
  developmentStore: StoreApi<DevelopmentStore>;
}) {
  const { moduleId = "", layerId = "", componentTypeId = "", componentId = "" } =
    useParams();
  const logic = useComponentDetailLogic(
    architectureStore,
    developmentStore,
    moduleId,
    layerId,
    componentTypeId,
    componentId,
  );

  return (
    <ComponentDetailTemplate
      moduleId={moduleId}
      componentId={componentId}
      module={logic.module}
      layerId={logic.layerId}
      layerName={logic.layerName}
      componentTypeId={logic.componentTypeId}
      componentTypeName={logic.componentTypeName}
      componentName={logic.componentName}
      boundaryId={logic.boundaryId}
      boundaryName={logic.boundaryName}
      componentTypeDetails={logic.componentTypeDetails}
      componentTypeLoading={logic.componentTypeLoading}
      componentTypeError={logic.componentTypeError}
      details={logic.details}
      detailsLoading={logic.detailsLoading}
      detailsError={logic.detailsError}
      saveError={logic.saveError}
      boundaries={logic.boundaries}
      capabilities={logic.capabilities}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationError={logic.specificationError}
      specificationSaveError={logic.specificationSaveError}
      savingSpecification={logic.savingSpecification}
      saveSpecification={logic.saveSpecification}
      generalForm={logic.generalForm}
      onGeneralSubmit={logic.onGeneralSubmit}
      savingGeneral={logic.savingGeneral}
      editing={logic.editing}
      setEditing={logic.setEditing}
      effectivePlaceholders={logic.effectivePlaceholders}
      placeholderStates={logic.placeholderStates}
      savePlaceholder={logic.savePlaceholder}
      reloadPlaceholder={(placeholderId) =>
        void logic.reloadPlaceholder(placeholderId)
      }
      savingPlaceholderId={logic.savingPlaceholderId}
      tab={logic.tab}
      onTabChange={logic.setTab}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useLayerDetailLogic } from "../../hooks/useLayerDetailLogic";
import { LayerDetailTemplate } from "../templates/LayerDetailTemplate";

export function LayerDetailPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId, architectureId = "", layerId = "" } = useParams();
  const ownerId = moduleId ?? architectureId;
  const logic = useLayerDetailLogic(store, ownerId, layerId);

  return (
    <LayerDetailTemplate
      moduleId={ownerId}
      layerId={layerId}
      module={logic.module}
      layer={logic.layer}
      architecture={logic.architecture}
      architectureScoped={logic.architectureScoped}
      bottomLayers={logic.bottomLayers}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationError={logic.specificationError}
      savingSpecification={logic.savingSpecification}
      specificationSaveError={logic.specificationSaveError}
      saveSpecification={logic.saveSpecification}
      creatingComponentType={logic.creatingComponentType}
      setCreatingComponentType={logic.setCreatingComponentType}
      savingComponentType={logic.savingComponentType}
      componentTypeCreationError={logic.componentTypeCreationError}
      onCreateComponentType={logic.createComponentType}
      editingLayer={logic.editingLayer}
      setEditingLayer={logic.setEditingLayer}
      savingLayer={logic.savingLayer}
      layerSaveError={logic.layerSaveError}
      onSaveLayer={logic.saveLayer}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
      onRetry={logic.reload}
      onRetrySpecification={logic.reloadSpecification}
      tab={logic.tab}
      onTabChange={logic.setTab}
    />
  );
}

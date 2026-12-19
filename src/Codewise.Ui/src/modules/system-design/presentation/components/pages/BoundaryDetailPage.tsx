import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useBoundaryDetailLogic } from "../../hooks/useBoundaryDetailLogic";
import { BoundaryDetailTemplate } from "../templates/BoundaryDetailTemplate";

export function BoundaryDetailPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { boundaryId = "" } = useParams();
  const logic = useBoundaryDetailLogic(store, boundaryId);

  return (
    <BoundaryDetailTemplate
      boundaryId={boundaryId}
      boundary={logic.boundary}
      boundaries={logic.boundaries}
      details={logic.details}
      detailsLoading={logic.detailsLoading}
      detailsError={logic.detailsError}
      saveError={logic.saveError}
      boundaryForm={{
        register: logic.boundaryForm.register,
        handleSubmit: logic.boundaryForm.handleSubmit,
        errors: logic.boundaryForm.formState.errors,
      }}
      onBoundarySubmit={logic.onBoundarySubmit}
      savingBoundary={logic.savingBoundary}
      editing={logic.editing}
      setEditing={logic.setEditing}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationError={logic.specificationError}
      specificationSaveError={logic.specificationSaveError}
      saveSpecification={logic.saveSpecification}
      savingSpecification={logic.savingSpecification}
      usedBy={logic.usedBy}
      usedByModules={logic.usedByModules}
      usedByList={{
        searchTerm: logic.usedByList.searchTerm,
        pagingOptions: logic.usedByList.pagingOptions,
        items: logic.usedByList.pageResult.items,
        totalItemsCount: logic.usedByList.pageResult.totalItemsCount,
        setSearchTerm: logic.usedByList.setSearchTerm,
        onPageChange: logic.usedByList.onPageChange,
        onPageSizeChange: logic.usedByList.onPageSizeChange,
      }}
      tab={logic.tab}
      onTabChange={logic.setTab}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

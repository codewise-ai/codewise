import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useModuleComponentsLogic } from "../../hooks/useModuleComponentsLogic";
import { ModuleComponentsTemplate } from "../templates/ModuleComponentsTemplate";

export function ModuleComponentsPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId = "" } = useParams();
  const logic = useModuleComponentsLogic(store, moduleId);

  return (
    <ModuleComponentsTemplate
      moduleId={logic.moduleId}
      moduleName={logic.module?.name ?? moduleId}
      totalComponents={logic.totalComponents}
      componentTypeCount={logic.componentTypeCount}
      layerCount={logic.layerCount}
      filters={logic.filters}
      componentTypeOptions={logic.options.componentTypes}
      boundaryOptions={logic.options.boundaries}
      layerOptions={logic.options.layers}
      onFilterChange={logic.updateFilters}
      onClearFilters={logic.clearFilters}
      list={{
        searchTerm: logic.list.searchTerm,
        pagingOptions: logic.list.pagingOptions,
        items: logic.list.pageResult.items,
        totalItemsCount: logic.list.pageResult.totalItemsCount,
        onSearchChange: logic.list.setSearchTerm,
        onSearchSubmit: logic.list.setSearchTerm,
        onClearSearch: () => logic.list.setSearchTerm(""),
        onPageChange: logic.list.onPageChange,
      }}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      moduleFound={logic.module !== null}
      errors={logic.errors}
      onRetry={logic.reload}
    />
  );
}

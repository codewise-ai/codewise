import { useParams } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useModuleCapabilitiesLogic } from "../../hooks/useModuleCapabilitiesLogic";
import { ModuleCapabilitiesTemplate } from "../templates/ModuleCapabilitiesTemplate";

export function ModuleCapabilitiesPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId = "" } = useParams();
  const logic = useModuleCapabilitiesLogic(store, moduleId);

  return (
    <ModuleCapabilitiesTemplate
      moduleId={logic.moduleId}
      moduleName={logic.module?.name ?? moduleId}
      totalCapabilities={logic.totalCapabilities}
      capabilityTypeCount={logic.capabilityTypeCount}
      filters={logic.filters}
      capabilityTypeOptions={logic.options.capabilityTypes}
      boundaryOptions={logic.options.boundaries}
      componentTypeOptions={logic.options.componentTypes}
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

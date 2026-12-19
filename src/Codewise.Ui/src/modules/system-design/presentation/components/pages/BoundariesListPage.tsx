import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useBoundariesListLogic } from "../../hooks/useBoundariesListLogic";
import { BoundariesListTemplate } from "../templates/BoundariesListTemplate";

export function BoundariesListPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const logic = useBoundariesListLogic(store);

  return (
    <BoundariesListTemplate
      rows={logic.rows}
      totalCount={logic.totalCount}
      allCount={logic.allCount}
      pageIndex={logic.pageIndex}
      pageSize={logic.pageSize}
      searchTerm={logic.searchTerm}
      onSearchTermChange={logic.setSearchTerm}
      onPageChange={logic.onPageChange}
      onPageSizeChange={logic.onPageSizeChange}
      creating={logic.creating}
      setCreating={logic.setCreating}
      saving={logic.saving}
      creationError={logic.creationError}
      onCreateBoundary={logic.createBoundary}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}

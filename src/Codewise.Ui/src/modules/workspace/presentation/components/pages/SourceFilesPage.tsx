import type { StoreApi } from "zustand/vanilla";

import type { CoverageStore } from "@/modules/shared/application";
import { useSourceFilesLogic } from "../../hooks/useSourceFilesLogic";
import { SourceFilesTemplate } from "../templates/SourceFilesTemplate";

export function SourceFilesPage({
  store,
}: {
  store: StoreApi<CoverageStore>;
}) {
  const logic = useSourceFilesLogic(store);

  return (
    <SourceFilesTemplate
      report={logic.report}
      status={logic.status}
      onStatusChange={logic.setStatus}
      counts={logic.counts}
      includeIgnored={logic.includeIgnored}
      onIncludeIgnoredChange={logic.setIncludeIgnored}
      list={{
        searchTerm: logic.list.searchTerm,
        pagingOptions: logic.list.pagingOptions,
        items: logic.list.pageResult.items,
        totalItemsCount: logic.list.pageResult.totalItemsCount,
        onSearchSubmit: logic.list.setSearchTerm,
        onClear: () => logic.list.setSearchTerm(""),
        onPageChange: logic.list.onPageChange,
        onPageSizeChange: logic.list.onPageSizeChange,
      }}
      loading={logic.loading}
      errors={logic.errors}
      onReload={logic.reload}
    />
  );
}

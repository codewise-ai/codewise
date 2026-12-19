import { Route, Routes } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { BoundariesListPage } from "./components/pages/BoundariesListPage";
import { BoundaryDetailPage } from "./components/pages/BoundaryDetailPage";

/** Mounted at `system/boundaries/*`: boundary catalog pages. */
export function SoftwareDesignRoutes({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  return (
    <Routes>
      <Route index element={<BoundariesListPage store={store} />} />
      <Route path=":boundaryId" element={<BoundaryDetailPage store={store} />} />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

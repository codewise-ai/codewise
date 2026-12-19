import { Route, Routes } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import type { ArchitectureDesignStore } from "../application/stores/architecture-design-logic";
import { ArchitectureCatalogPage } from "./components/pages/ArchitectureCatalogPage";
import { ArchitectureDesignPage } from "./components/pages/ArchitectureDesignPage";
import { ArchitectureDetailPage } from "./components/pages/ArchitectureDetailPage";
import { CapabilityTypePage } from "./components/pages/CapabilityTypePage";
import { CapabilityTypesListPage } from "./components/pages/CapabilityTypesListPage";
import { ComponentTypePage } from "./components/pages/ComponentTypePage";
import { LayerDetailPage } from "./components/pages/LayerDetailPage";
import { ModuleDetailPage } from "./components/pages/ModuleDetailPage";

/**
 * System Design arranges modules. Module structure is not edited here: the module page
 * shows its identity, the architecture it points at, and its boundaries.
 */
export function ArchitectureDesignRoutes({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  return (
    <Routes>
      <Route index element={<ArchitectureDesignPage store={store} />} />
      <Route path=":moduleId" element={<ModuleDetailPage store={store} />} />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

/**
 * Architecture owns its design: the catalog, one definition, and the structure pages that
 * edit it. Workspace-level recipes live in their own module.
 */
export function ArchitectureCatalogRoutes({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  return (
    <Routes>
      <Route index element={<ArchitectureCatalogPage store={store} />} />
      <Route path=":architectureId" element={<ArchitectureDetailPage store={store} />} />
      <Route
        path=":architectureId/layers/:layerId"
        element={<LayerDetailPage store={store} />}
      />
      <Route
        path=":architectureId/layers/:layerId/types/:componentTypeId"
        element={<ComponentTypePage store={store} />}
      />
      <Route
        path=":architectureId/capability-types"
        element={<CapabilityTypesListPage store={store} />}
      />
      <Route
        path=":architectureId/capability-types/:capabilityTypeId"
        element={<CapabilityTypePage store={store} />}
      />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

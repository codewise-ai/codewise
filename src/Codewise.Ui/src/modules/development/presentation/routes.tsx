import { Navigate, Route, Routes } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import type { DevelopmentStore } from "../application/stores/development-logic";
import { CapabilityFolderPage } from "./components/pages/CapabilityFolderPage";
import { ComponentDetailPage } from "./components/pages/ComponentDetailPage";
import { DevelopmentOverviewPage } from "./components/pages/DevelopmentOverviewPage";
import { ModuleCapabilitiesPage } from "./components/pages/ModuleCapabilitiesPage";
import { ModuleComponentsPage } from "./components/pages/ModuleComponentsPage";

export function DevelopmentRoutes({
  architectureStore,
  developmentStore,
}: {
  architectureStore: StoreApi<ArchitectureDesignStore>;
  developmentStore: StoreApi<DevelopmentStore>;
}) {
  return (
    <Routes>
      <Route
        index
        element={<DevelopmentOverviewPage store={architectureStore} />}
      />
      <Route
        path=":moduleId"
        element={<Navigate to="components" replace />}
      />
      <Route
        path=":moduleId/components"
        element={<ModuleComponentsPage store={architectureStore} />}
      />
      <Route
        path=":moduleId/capabilities"
        element={<ModuleCapabilitiesPage store={architectureStore} />}
      />
      <Route
        path=":moduleId/capabilities/:capabilityTypeId/:capabilityId"
        element={<CapabilityFolderPage store={architectureStore} />}
      />
      <Route
        path=":moduleId/:layerId/:componentTypeId/:componentId"
        element={
          <ComponentDetailPage
            architectureStore={architectureStore}
            developmentStore={developmentStore}
          />
        }
      />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

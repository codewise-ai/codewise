import { Suspense } from "react";
import { Navigate, Route, Routes } from "react-router-dom";

import { NotFoundPage } from "@/modules/shared/presentation/components/pages/NotFoundPage";
import { LoadingPanel } from "@/modules/shared/presentation/components/ui";
import type { AppModules } from "./setupApp";

function RouteFallback() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-canvas p-6">
      <LoadingPanel label="Loading page" className="w-full max-w-md" />
    </div>
  );
}

export default function AppRoutes({ modules }: { modules: AppModules }) {
  const Layout = modules.appLayout;

  return (
    <Suspense fallback={<RouteFallback />}>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<modules.WorkspaceRoutes />} />

          <Route
            path="architecture/*"
            element={<modules.CatalogRoutes />}
          />

          <Route
            path="system/boundaries/*"
            element={<modules.SoftwareRoutes />}
          />

          <Route
            path="system/*"
            element={<modules.ArchitectureRoutes />}
          />

          <Route path="software/*" element={<Navigate to="/system" replace />} />

          <Route
            path="development/recipes/*"
            element={<modules.RecipeRoutes />}
          />

          <Route
            path="development/*"
            element={<modules.DevelopmentRoutes />}
          />

          <Route
            path="workspace/*"
            element={<modules.WorkspaceAreaRoutes />}
          />

          <Route path="assets/*" element={<modules.AssetsRoutes />} />

          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </Suspense>
  );
}

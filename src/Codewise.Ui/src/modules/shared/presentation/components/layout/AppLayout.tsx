import { Outlet } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { AppTopbar } from "./AppTopbar";
import { MobileNav } from "./MobileNav";

export function AppLayout({
  workspaceStore,
}: {
  workspaceStore: StoreApi<WorkspaceStore>;
}) {
  return (
    <div className="min-h-screen bg-canvas text-ink">
      <AppTopbar workspaceStore={workspaceStore} />

      <main className="mx-auto w-full max-w-[1440px] px-4 pt-6 pb-24 sm:px-6 md:pb-10 lg:px-7 lg:pt-7">
        <Outlet />
      </main>

      <MobileNav />
    </div>
  );
}

import { Link, NavLink } from "react-router-dom";
import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { ThemeToggle } from "@/modules/shared/presentation/components/ui";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { ROUTES } from "../../constants/ROUTES";
import { NAVIGATION_ITEMS } from "../../types/navigation";
import { BrandLogo } from "./BrandLogo";
import { SearchCommand } from "./SearchCommand";
import { WorkspaceMenu } from "./WorkspaceMenu";

export function AppTopbar({
  workspaceStore,
}: {
  workspaceStore: StoreApi<WorkspaceStore>;
}) {
  return (
    <header className="sticky top-0 z-40 border-b border-line bg-canvas/70 backdrop-blur-xl">
      <div className="mx-auto flex h-[62px] w-full max-w-[1440px] items-center gap-6 px-4 sm:px-6 lg:px-7">
        <Link
          to={ROUTES.OVERVIEW}
          className="flex shrink-0 items-center"
          aria-label="Codewise overview"
        >
          <BrandLogo />
        </Link>

        <nav aria-label="Primary" className="hidden items-center gap-0.5 md:flex">
          {NAVIGATION_ITEMS.map((item) => (
            <NavLink
              key={item.id}
              to={item.to}
              end={item.to === ROUTES.OVERVIEW}
              className={({ isActive }) =>
                cn(
                  "rounded-lg px-2.5 py-1.5 text-[12px] font-semibold transition",
                  isActive
                    ? "bg-panel-2 text-ink"
                    : "text-muted hover:bg-soft hover:text-ink",
                )
              }
            >
              {item.label}
            </NavLink>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-2">
          <SearchCommand />
          <WorkspaceMenu store={workspaceStore} />
          <ThemeToggle />
        </div>
      </div>
    </header>
  );
}

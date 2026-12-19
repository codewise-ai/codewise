import { NavLink } from "react-router-dom";

import { cn } from "@/modules/shared/presentation/utils/cn";
import { ROUTES } from "../../constants/ROUTES";
import { NAVIGATION_ITEMS } from "../../types/navigation";

export function MobileNav() {
  return (
    <nav
      aria-label="Primary"
      className="fixed right-0 bottom-0 left-0 z-40 border-t border-line bg-canvas/95 pb-[env(safe-area-inset-bottom)] backdrop-blur-lg md:hidden"
    >
      <ul className="mx-auto flex h-[58px] w-full max-w-[1440px] items-stretch">
        {NAVIGATION_ITEMS.map((item) => {
          const Icon = item.icon;

          return (
            <li key={item.id} className="flex-1">
              <NavLink
                to={item.to}
                end={item.to === ROUTES.OVERVIEW}
                className={({ isActive }) =>
                  cn(
                    "flex h-full flex-col items-center justify-center gap-1 text-[8px] font-semibold transition",
                    isActive ? "text-brand" : "text-dim",
                  )
                }
              >
                <Icon aria-hidden="true" className="size-4" />
                <span>{item.shortLabel}</span>
              </NavLink>
            </li>
          );
        })}
      </ul>
    </nav>
  );
}

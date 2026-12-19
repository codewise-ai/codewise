import { useEffect, useRef, useState, type ReactNode } from "react";
import {
  ChevronDown,
  FileCode2,
  FolderOpen,
  LayoutDashboard,
  Package,
  RefreshCw,
  ShieldCheck,
} from "lucide-react";
import { Link, useLocation } from "react-router-dom";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { WorkspaceStore } from "@/modules/shared/application";
import { ROUTES } from "../../constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";

export function WorkspaceMenu({ store }: { store: StoreApi<WorkspaceStore> }) {
  const state = useStore(store);
  const location = useLocation();
  const [open, setOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) {
      return;
    }

    function onPointerDown(event: PointerEvent) {
      if (rootRef.current && !rootRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    }

    function onKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
      }
    }

    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);

    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
    };
  }, [open]);

  useEffect(() => {
    setOpen(false);
  }, [location.pathname]);

  const coverage = state.coverage;
  const path = state.workspace?.sourceDirectory;
  const isOverview = location.pathname === ROUTES.OVERVIEW;
  const isWorkspaceArea =
    isOverview ||
    location.pathname === ROUTES.WORKSPACE.ROOT ||
    location.pathname === ROUTES.WORKSPACE.FILES ||
    location.pathname === ROUTES.WORKSPACE.VERIFY ||
    location.pathname === ROUTES.ASSETS;

  return (
    <div ref={rootRef} className="relative">
      <button
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        onClick={() => setOpen((current) => !current)}
        className={cn(
          "inline-flex h-[30px] items-center gap-2 rounded-full border px-2.5 text-[10.5px] transition",
          open || isWorkspaceArea
            ? "border-brand/30 bg-brand/5 text-ink"
            : "border-line bg-soft text-muted hover:text-ink",
        )}
      >
        <span
          aria-hidden="true"
          className="size-1.5 shrink-0 rounded-full bg-brand shadow-[0_0_10px_var(--cw-accent)]"
        />
        <span className="font-semibold">Workspace</span>
        <ChevronDown
          aria-hidden="true"
          className={cn("size-3 transition", open && "rotate-180")}
        />
      </button>

      {open ? (
        <div
          role="menu"
          className="absolute top-[calc(100%+8px)] right-0 z-50 w-[278px] rounded-xl border border-line bg-panel p-1.5 shadow-[var(--cw-shadow)]"
        >
          <div className="border-b border-line-2 px-2 py-2.5">
            <strong className="block truncate font-mono text-[10px] text-ink/80">
              {path ?? "Local workspace"}
            </strong>
            <small className="mt-1 block text-[9px] text-dim">
              codewise.yaml ·{" "}
              {coverage
                ? `${coverage.totalFiles.toLocaleString("en-US")} files in scope · ${coverage.percent}% covered`
                : "coverage not loaded"}
            </small>
          </div>

          <MenuLink
            to={ROUTES.WORKSPACE.ROOT}
            icon={<LayoutDashboard aria-hidden="true" className="size-3.5" />}
            label="Workspace overview"
            active={location.pathname === ROUTES.WORKSPACE.ROOT}
          />
          <MenuLink
            to={ROUTES.WORKSPACE.FILES}
            icon={<FileCode2 aria-hidden="true" className="size-3.5" />}
            label="Source files"
            trailing={
              coverage ? coverage.totalFiles.toLocaleString("en-US") : undefined
            }
          />
          <MenuLink
            to={ROUTES.WORKSPACE.VERIFY}
            icon={<ShieldCheck aria-hidden="true" className="size-3.5" />}
            label="Verify model"
          />
          <MenuLink
            to={ROUTES.ASSETS}
            icon={<Package aria-hidden="true" className="size-3.5" />}
            label="Assets"
          />

          <hr className="my-1 border-line-2" />

          <button
            type="button"
            role="menuitem"
            className="flex w-full items-center gap-2 rounded-lg px-2 py-2 text-left text-[11px] font-semibold text-muted transition hover:bg-soft hover:text-ink"
            onClick={() => {
              setOpen(false);
              void state.load();
            }}
          >
            <RefreshCw
              aria-hidden="true"
              className={cn(
                "size-3.5 text-dim",
                state.loading && "animate-spin",
              )}
            />
            Re-scan workspace
          </button>

          <button
            type="button"
            role="menuitem"
            disabled
            title="Open folder is available in the desktop app"
            className="flex w-full cursor-not-allowed items-center gap-2 rounded-lg px-2 py-2 text-left text-[11px] font-semibold text-dim opacity-60"
          >
            <FolderOpen aria-hidden="true" className="size-3.5" />
            Open folder
          </button>
        </div>
      ) : null}
    </div>
  );
}

function MenuLink({
  to,
  icon,
  label,
  trailing,
  active = false,
}: {
  to: string;
  icon: ReactNode;
  label: string;
  trailing?: string;
  active?: boolean;
}) {
  return (
    <Link
      to={to}
      role="menuitem"
      className={cn(
        "flex items-center gap-2 rounded-lg px-2 py-2 text-[11px] font-semibold transition",
        active
          ? "bg-brand-soft text-brand"
          : "text-muted hover:bg-soft hover:text-ink",
      )}
    >
      <span className="text-dim">{icon}</span>
      <span className="flex-1">{label}</span>
      {trailing ? (
        <em className="font-mono text-[9px] font-normal text-dim not-italic">
          {trailing}
        </em>
      ) : null}
    </Link>
  );
}

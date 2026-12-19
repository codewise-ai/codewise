import { useEffect, useMemo, useRef, useState } from "react";
import { CornerDownLeft, Search } from "lucide-react";
import { useNavigate } from "react-router-dom";

import { ROUTES } from "../../constants/ROUTES";
import { NAVIGATION_ITEMS } from "../../types/navigation";

interface Destination {
  label: string;
  hint: string;
  to: string;
  phase: number;
}

const DESTINATIONS: Destination[] = [
  ...NAVIGATION_ITEMS.map((item) => ({
    label: item.label,
    hint: item.description,
    to: item.to,
    phase: item.phase,
  })),
  {
    label: "Recipes",
    hint: "Development change plans across modules",
    to: ROUTES.RECIPES,
    phase: 6,
  },
  {
    label: "Workspace",
    hint: "Directory, coverage and configuration",
    to: ROUTES.WORKSPACE.ROOT,
    phase: 1,
  },
  {
    label: "Source files",
    hint: "Workspace coverage",
    to: ROUTES.WORKSPACE.FILES,
    phase: 7,
  },
  {
    label: "Assets",
    hint: "Model item assets",
    to: ROUTES.ASSETS,
    phase: 7,
  },
];

export function SearchCommand() {
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      const target = event.target as HTMLElement | null;
      const typing =
        target?.tagName === "INPUT" ||
        target?.tagName === "TEXTAREA" ||
        target?.tagName === "SELECT" ||
        target?.isContentEditable;

      if (event.key === "/" && !typing) {
        event.preventDefault();
        setOpen(true);
      }

      if (event.key === "Escape") {
        setOpen(false);
      }
    }

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);

  useEffect(() => {
    if (open) {
      setQuery("");
      window.setTimeout(() => inputRef.current?.focus(), 0);
    }
  }, [open]);

  const results = useMemo(() => {
    const needle = query.trim().toLowerCase();
    if (!needle) {
      return DESTINATIONS;
    }

    return DESTINATIONS.filter(
      (item) =>
        item.label.toLowerCase().includes(needle) ||
        item.hint.toLowerCase().includes(needle),
    );
  }, [query]);

  function go(to: string) {
    setOpen(false);
    navigate(to);
  }

  return (
    <>
      <button
        type="button"
        className="hidden h-[34px] w-[230px] items-center gap-2 rounded-lg border border-line bg-canvas-2 px-2.5 text-[11px] text-dim transition hover:border-brand/30 lg:flex"
        onClick={() => setOpen(true)}
        aria-label="Search Codewise"
      >
        <Search aria-hidden="true" className="size-3.5" />
        <span className="flex-1 text-left">Search anything…</span>
        <kbd className="rounded border border-line px-1 font-mono text-[10px]">
          /
        </kbd>
      </button>

      <button
        type="button"
        className="grid size-[30px] place-items-center rounded-lg border border-line text-muted lg:hidden"
        onClick={() => setOpen(true)}
        aria-label="Search Codewise"
      >
        <Search aria-hidden="true" className="size-[14px]" />
      </button>

      {open ? (
        <div
          className="fixed inset-0 z-50 flex items-start justify-center bg-black/55 px-4 pt-[12vh] backdrop-blur-sm"
          role="presentation"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) {
              setOpen(false);
            }
          }}
        >
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Search Codewise"
            className="w-full max-w-[560px] overflow-hidden rounded-xl border border-line bg-panel shadow-[var(--cw-shadow)]"
          >
            <div className="flex items-center gap-2 border-b border-line px-3">
              <Search aria-hidden="true" className="size-4 text-dim" />
              <input
                ref={inputRef}
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Search stages and pages…"
                className="h-11 flex-1 bg-transparent text-[13px] outline-none placeholder:text-dim"
                aria-label="Search query"
              />
              <kbd className="rounded border border-line px-1.5 py-0.5 font-mono text-[10px] text-dim">
                Esc
              </kbd>
            </div>

            <div className="max-h-[50vh] overflow-y-auto p-2">
              {results.length === 0 ? (
                <p className="px-3 py-6 text-center text-[11px] text-dim">
                  No matches yet.
                </p>
              ) : (
                <ul className="space-y-0.5">
                  {results.map((item) => (
                    <li key={item.to}>
                      <button
                        type="button"
                        className="flex w-full items-center gap-3 rounded-lg px-3 py-2 text-left transition hover:bg-soft"
                        onClick={() => go(item.to)}
                      >
                        <span className="min-w-0 flex-1">
                          <span className="block text-[12px] font-medium">
                            {item.label}
                          </span>
                          <span className="block text-[10px] text-dim">
                            {item.hint}
                          </span>
                        </span>
                        <span className="rounded border border-line px-1.5 py-0.5 font-mono text-[9px] text-dim">
                          Phase {item.phase}
                        </span>
                        <CornerDownLeft
                          aria-hidden="true"
                          className="size-3.5 text-dim"
                        />
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>
        </div>
      ) : null}
    </>
  );
}

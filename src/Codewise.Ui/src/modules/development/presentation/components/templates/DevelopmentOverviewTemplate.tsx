import { useState } from "react";
import { Search } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
} from "@/modules/shared/presentation/components/ui";
import type { DevelopmentModuleOverviewItem } from "../../hooks/useDevelopmentOverviewLogic";
import {
  developmentArchitectureHref,
  developmentBoundaryHref,
  moduleCapabilitiesHref,
  moduleComponentsHref,
} from "../../utils/format";

export interface DevelopmentOverviewTemplateProps {
  modules: DevelopmentModuleOverviewItem[];
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
}

export function DevelopmentOverviewTemplate({
  modules,
  loading,
  modelLoaded,
  errors,
  onRetry,
}: DevelopmentOverviewTemplateProps) {
  const [query, setQuery] = useState("");
  const needle = query.trim().toLowerCase();
  const filtered = needle
    ? modules.filter(
        (module) =>
          module.name.toLowerCase().includes(needle) ||
          module.moduleId.toLowerCase().includes(needle) ||
          module.architectureId.toLowerCase().includes(needle) ||
          module.architectureName.toLowerCase().includes(needle) ||
          module.boundaries.some((boundary) =>
            boundary.name.toLowerCase().includes(needle),
          ),
      )
    : modules;

  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the development modules" />;
  }

  if (!modelLoaded) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
        action={<Button onClick={onRetry}>Try again</Button>}
      />
    );
  }

  const totalComponents = modules.reduce(
    (total, module) => total + module.componentCount,
    0,
  );
  const totalCapabilities = modules.reduce(
    (total, module) => total + module.capabilityCount,
    0,
  );

  return (
    <div className="space-y-4">
      <PageHeader
        title="Development"
        description="Modules, their components and capabilities."
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <span className="text-ink">Development</span>
          </>
        }
        actions={
          <>
            <label className="flex h-8 w-[210px] items-center gap-2 rounded-lg border border-line bg-canvas-2 px-2.5 text-dim">
              <Search aria-hidden="true" className="size-3.5 shrink-0" />
              <input
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Search modules."
                aria-label="Search modules"
                className="w-full bg-transparent text-[10.5px] text-ink outline-none placeholder:text-dim"
              />
            </label>
            <Link
              to="/development/recipes"
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
            >
              Recipes →
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the development model"
          onRetry={onRetry}
        />
      ) : null}

      {modules.length === 0 ? (
        <EmptyState
          title="No modules yet"
          description="Create the first module in System Design to see its components and capabilities here."
          action={
            <Link
              to="/system"
              className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[10.5px] font-semibold text-[color:var(--cw-accent-ink)]"
            >
              Open System Design
            </Link>
          }
        />
      ) : filtered.length === 0 ? (
        <EmptyState
          title="No modules match"
          description={`Nothing matches "${query}". Clear the search to see all modules.`}
          action={
            <Button size="sm" variant="outline" onClick={() => setQuery("")}>
              Clear search
            </Button>
          }
        />
      ) : (
        <>
          <div className="grid gap-2.5 md:grid-cols-2">
            {filtered.map((module) => (
              <article
                key={module.moduleId}
                className="flex flex-col rounded-xl border border-line bg-panel p-4"
              >
                <div className="flex items-start gap-2.5">
                  <span
                    aria-hidden="true"
                    className="mt-1.5 size-1.5 shrink-0 rounded-full bg-brand"
                  />
                  <div className="min-w-0 flex-1">
                    <h2 className="truncate text-[13px] font-semibold">
                      <Link
                        to={moduleComponentsHref(module.moduleId)}
                        className="hover:text-brand"
                      >
                        {module.name}
                      </Link>
                    </h2>
                    <p className="mt-0.5 text-[9.5px] text-dim">
                      Architecture{" "}
                      <Link
                        to={developmentArchitectureHref(module.architectureId)}
                        title={module.architectureName}
                        className="font-mono text-[9px] text-brand hover:text-ink"
                      >
                        {module.architectureId} ↗
                      </Link>
                    </p>
                  </div>
                </div>

                <div className="mt-3 grid grid-cols-2 gap-2">
                  <Link
                    to={moduleComponentsHref(module.moduleId)}
                    className="rounded-lg bg-soft p-2.5 transition hover:bg-soft-2"
                  >
                    <span className="block text-[8px] font-semibold tracking-[0.55px] text-dim uppercase">
                      Components
                    </span>
                    <strong className="mt-1 block text-[18px] leading-none font-semibold">
                      {module.componentCount}
                    </strong>
                    <span className="mt-1.5 block text-[9px] font-semibold text-brand">
                      Open components →
                    </span>
                  </Link>
                  <Link
                    to={moduleCapabilitiesHref(module.moduleId)}
                    className="rounded-lg bg-soft p-2.5 transition hover:bg-soft-2"
                  >
                    <span className="block text-[8px] font-semibold tracking-[0.55px] text-dim uppercase">
                      Capabilities
                    </span>
                    <strong className="mt-1 block text-[18px] leading-none font-semibold">
                      {module.capabilityCount}
                    </strong>
                    <span className="mt-1.5 block text-[9px] font-semibold text-brand">
                      Open capabilities →
                    </span>
                  </Link>
                </div>

                <div className="mt-3">
                  <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
                    Boundaries{" "}
                    <span className="font-normal tracking-normal normal-case">
                      · System Design
                    </span>
                  </p>
                  <div className="mt-1.5 flex flex-wrap gap-1.5">
                    {module.boundaries.length === 0 ? (
                      <span className="text-[9.5px] text-dim">
                        No boundaries bound to this module.
                      </span>
                    ) : (
                      module.boundaries.map((boundary) => (
                        <Link
                          key={boundary.id}
                          to={developmentBoundaryHref(boundary.id)}
                          title={`Open ${boundary.name} in System Design`}
                          className="inline-flex items-center gap-1 rounded-[5px] border border-violet/20 bg-violet/10 px-1.5 py-0.5 text-[9px] text-violet transition hover:border-violet/40 hover:text-ink"
                        >
                          {boundary.name}
                          <span aria-hidden="true" className="text-[8px] opacity-60">
                            ↗
                          </span>
                        </Link>
                      ))
                    )}
                  </div>
                </div>
              </article>
            ))}
          </div>

          <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
            <span>
              {modules.length} modules · {totalComponents} components ·{" "}
              {totalCapabilities} capabilities
            </span>
            <span>Select a module to open its components or capabilities</span>
          </div>
        </>
      )}
    </div>
  );
}

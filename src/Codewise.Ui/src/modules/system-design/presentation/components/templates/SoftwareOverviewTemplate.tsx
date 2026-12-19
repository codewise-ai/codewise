import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import type { ModuleDto } from "@/modules/software-architecture";
import { moduleSoftwareStats } from "../../hooks/useSoftwareOverviewLogic";
import { boundariesListHref } from "../../utils/format";
import { cn } from "@/modules/shared/presentation/utils/cn";

export interface SoftwareOverviewTemplateProps {
  modules: ModuleDto[];
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function SoftwareOverviewTemplate({
  modules,
  loading,
  modelLoaded,
  errors,
}: SoftwareOverviewTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the software design" />;
  }

  if (!modelLoaded) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
      />
    );
  }

  return (
    <div className="space-y-4">
      <PageHeader
        title="Boundaries"
        description="One row per module — drill into its boundaries."
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <span className="text-ink">Boundaries</span>
          </>
        }
        actions={
          <Link
            to="/system"
            className="inline-flex h-8 items-center rounded-lg border border-line px-2.5 text-[11px] font-semibold text-brand hover:text-ink"
            title="Create modules in System Design"
          >
            + New module
          </Link>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the model" />
      ) : null}

      <SectionCard title="Modules">
        {modules.length === 0 ? (
          <p className="py-3 text-center text-[10.5px] text-dim">
            No modules in the workspace.
          </p>
        ) : (
          <div className="space-y-1">
            {modules.map((module, index) => {
              const stats = moduleSoftwareStats(module);

              return (
                <div
                  key={module.id}
                  className="flex flex-wrap items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 sm:flex-nowrap"
                >
                  <span
                    aria-hidden="true"
                    className={cn(
                      "size-1.5 shrink-0 rounded-full",
                      index === 0 ? "bg-brand" : "bg-info",
                    )}
                  />
                  <span className="min-w-0 flex-1">
                    <strong className="block truncate text-[11px] font-semibold">
                      {module.name}
                    </strong>
                    <small className="mt-0.5 block truncate text-[9px] text-dim">
                      {stats.boundaries} boundaries · {stats.root} root ·{" "}
                      {stats.shared} shared
                    </small>
                  </span>
                  <Link
                    to={boundariesListHref()}
                    className="inline-flex h-7 items-center gap-1.5 rounded-lg border border-line px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
                  >
                    Boundaries →
                  </Link>
                </div>
              );
            })}
          </div>
        )}
      </SectionCard>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>One row per module</span>
        <span>Drill into its boundaries</span>
      </div>
    </div>
  );
}

import { RefreshCw } from "lucide-react";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
} from "@/modules/shared/presentation/components/ui";
import type {
  ArchitectureDto,
  CoverageDto,
  WorkspaceDto,
} from "@/modules/shared/application/model/dtos/workspace";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { ConnectionPanel } from "../organisms/ConnectionPanel";
import { ModulesPanel } from "../organisms/ModulesPanel";
import { StagePipeline } from "../organisms/StagePipeline";
import { WorkspacePanel } from "../organisms/WorkspacePanel";

export interface OverviewTemplateProps {
  workspace: WorkspaceDto | null;
  summary: ArchitectureDto | null;
  coverage: CoverageDto | null;
  loadedAt: string | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onRefresh: () => void;
}

export function OverviewTemplate({
  workspace,
  summary,
  coverage,
  loadedAt,
  loading,
  errors,
  onRefresh,
}: OverviewTemplateProps) {
  return (
    <div className="space-y-4">
      <PageHeader
        kicker="Workspace / Overview"
        title="Overview"
        actions={
          <div className="flex h-[34px] items-center gap-2 rounded-lg border border-line bg-panel/40 px-3 text-[11px] text-muted">
            <span className="max-w-[180px] truncate font-mono text-[10.5px] text-ink/80 sm:max-w-[320px]">
              {workspace?.sourceDirectory ?? "Workspace not reported"}
            </span>
            <span className="flex shrink-0 items-center gap-1.5 text-[10px] text-brand">
              <span
                aria-hidden="true"
                className="size-1 rounded-full bg-brand"
              />
              Model loaded
            </span>
            <button
              type="button"
              onClick={onRefresh}
              disabled={loading}
              aria-label="Refresh workspace"
              title="Refresh workspace"
              className="grid size-5 place-items-center rounded text-dim transition hover:text-ink disabled:opacity-50"
            >
              <RefreshCw
                aria-hidden="true"
                className={cn("size-3.5", loading && "animate-spin")}
              />
            </button>
          </div>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the workspace"
          onRetry={onRefresh}
        />
      ) : null}

      {loading && !summary ? (
        <LoadingPanel label="Reading the workspace model" />
      ) : summary ? (
        <>
          <StagePipeline summary={summary} />

          <div className="grid items-start gap-3 lg:grid-cols-[1.55fr_1fr]">
            <ModulesPanel modules={summary.modules} />

            <div className="grid content-start gap-3">
              <WorkspacePanel coverage={coverage} />
              <ConnectionPanel workspace={workspace} />
            </div>
          </div>

          <div className="flex items-center justify-between gap-3 text-[9.5px] text-dim">
            <span>Codewise · local architecture</span>
            <span>{loadedAt ? "Updated just now" : "Not loaded"}</span>
          </div>
        </>
      ) : (
        <EmptyState
          title="No workspace data"
          description="Start the Codewise host and refresh, or enable fixtures for an offline demo."
          action={
            <Button
              size="sm"
              onClick={onRefresh}
              icon={<RefreshCw aria-hidden="true" className="size-3.5" />}
            >
              Try again
            </Button>
          }
        />
      )}
    </div>
  );
}

import { RefreshCw } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  ErrorAlert,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import type {
  CoverageDto,
  WorkspaceDto,
} from "@/modules/shared/application/model/dtos/workspace";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { ConnectionPanel } from "../organisms/ConnectionPanel";

export interface WorkspaceTemplateProps {
  workspace: WorkspaceDto | null;
  coverage: CoverageDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onRescan: () => void;
}

export function WorkspaceTemplate({
  workspace,
  coverage,
  loading,
  errors,
  onRescan,
}: WorkspaceTemplateProps) {
  const percent = coverage?.percent ?? null;

  return (
    <div className="space-y-4">
      <PageHeader
        kicker="Workspace"
        title="Workspace"
        description="The folder Codewise reads, the model it stores, and the files it controls."
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <span className="text-ink">Workspace</span>
          </>
        }
        actions={
          <>
            <Button
              variant="outline"
              size="sm"
              loading={loading}
              onClick={onRescan}
              icon={<RefreshCw aria-hidden="true" className="size-3.5" />}
            >
              Re-scan
            </Button>
            <Button
              variant="ghost"
              size="sm"
              disabled
              title="Open folder is available in the desktop app"
            >
              Open folder
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not read the workspace"
          onRetry={onRescan}
        />
      ) : null}

      <ConnectionPanel
        workspace={workspace}
        detail={`codewise.yaml · .codewise/ · ${
          coverage
            ? `${coverage.totalFiles.toLocaleString("en-US")} source files in scope`
            : "coverage not loaded"
        }`}
        status={
          <Badge
            color={
              coverage &&
              (coverage.driftedFiles > 0 || coverage.unregisteredFiles > 0)
                ? "warning"
                : "success"
            }
            variant="soft"
          >
            {coverage &&
            (coverage.driftedFiles > 0 || coverage.unregisteredFiles > 0)
              ? "Needs attention"
              : "Synced"}
          </Badge>
        }
      />

      <div className="grid gap-2.5 sm:grid-cols-2 lg:grid-cols-4">
        <WorkspaceStat label="Coverage" value={percent !== null ? `${percent}%` : "—"} />
        <WorkspaceStat
          label="Source files"
          value={coverage ? coverage.totalFiles.toLocaleString("en-US") : "—"}
        />
        <WorkspaceStat
          label="Drifted"
          value={
            coverage ? coverage.driftedFiles.toLocaleString("en-US") : "—"
          }
          tone="amber"
        />
        <WorkspaceStat
          label="Ignored"
          value={
            coverage ? coverage.ignoredFiles.toLocaleString("en-US") : "—"
          }
        />
      </div>

      <div className="grid gap-3 lg:grid-cols-2">
        <SectionCard
          title="Ignore policy"
          actions={
            <span
              className="cursor-not-allowed text-dim"
              title="The ignore file is read-only in this view"
            >
              Open file →
            </span>
          }
        >
          <p className="text-[10.5px] leading-relaxed text-dim">
            Gitignore-style rules relative to{" "}
            <code className="font-mono text-ink/80">codewise.yaml</code>.
            Registered files stay visible even when a rule matches them.
          </p>
          <div className="mt-3 flex flex-wrap items-center gap-1.5">
            <Badge
              color={coverage?.ignoreFileExists ? "success" : "warning"}
              variant="soft"
            >
              {coverage?.ignoreFileExists ? "Rules loaded" : "No ignore file"}
            </Badge>
            <Badge
              color={
                coverage && coverage.ignoreErrorCount > 0 ? "warning" : "ghost"
              }
              variant="outline"
            >
              {coverage && coverage.ignoreErrorCount > 0
                ? `${coverage.ignoreErrorCount} warning`
                : "No warnings"}
            </Badge>
          </div>
        </SectionCard>

        <SectionCard title="Links">
          <div className="flex flex-wrap items-center gap-4 text-[10.5px] font-semibold text-brand">
            <Link to={ROUTES.WORKSPACE.FILES} className="hover:text-ink">
              Source files →
            </Link>
            <Link to={ROUTES.ASSETS} className="hover:text-ink">
              Assets →
            </Link>
            <Link to={ROUTES.WORKSPACE.VERIFY} className="hover:text-ink">
              Verify model →
            </Link>
          </div>
          <p className="mt-3 border-t border-line-2 pt-2.5 text-[10px] text-dim">
            Assets live next to the model, not in the source tree.
          </p>
        </SectionCard>
      </div>

      <div className="flex items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>Workspace is the fifth area, reachable from the header chip</span>
        <span>Local architecture</span>
      </div>
    </div>
  );
}

function WorkspaceStat({
  label,
  value,
  tone = "default",
}: {
  label: string;
  value: string;
  tone?: "default" | "amber";
}) {
  return (
    <div className="rounded-xl border border-line bg-panel p-3">
      <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
        {label}
      </p>
      <b
        className={cn(
          "mt-1.5 block text-[19px] leading-none font-semibold tabular-nums",
          tone === "amber" && "text-amber",
        )}
      >
        {value}
      </b>
    </div>
  );
}

import {
  Check,
  ChevronRight,
  RefreshCw,
  ShieldAlert,
  ShieldCheck,
  X,
} from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";
import type { VerifyCheck } from "../../hooks/useVerifyLogic";

export interface VerifyTemplateProps {
  checks: VerifyCheck[];
  hasFailures: boolean;
  coveragePercent: number;
  summary: {
    totalFiles: number;
    controlled: number;
    drifted: number;
    unverified: number;
    unregistered: number;
    unmodeled: number;
    ignored: number;
    ignoredRegistered: number;
    architectureMismatches: number;
  } | null;
  loading: boolean;
  reportLoaded: boolean;
  errors: ApplicationError[] | null;
  onReload: () => void;
}

export function VerifyTemplate({
  checks,
  hasFailures,
  coveragePercent,
  summary,
  loading,
  reportLoaded,
  errors,
  onReload,
}: VerifyTemplateProps) {
  return (
    <div className="space-y-4">
      <PageHeader
        title="Verify model"
        description="Prove the workspace is usable: the model loads and the source tree still matches it."
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to={ROUTES.WORKSPACE.ROOT} className="hover:text-ink">
              Workspace
            </Link>
            <span>/</span>
            <span className="text-ink">Verify model</span>
          </>
        }
        actions={
          <>
            <Button
              size="sm"
              variant="outline"
              loading={loading}
              icon={<RefreshCw aria-hidden="true" className="size-3.5" />}
              onClick={onReload}
            >
              Re-run
            </Button>
            <Link
              to={ROUTES.WORKSPACE.FILES}
              className="inline-flex h-8 items-center gap-1.5 rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-ink transition hover:border-brand/40"
            >
              Source files
              <ChevronRight aria-hidden="true" className="size-3" />
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Verification could not run"
          onRetry={onReload}
        />
      ) : null}

      {loading && !reportLoaded ? (
        <LoadingPanel label="Verifying the workspace" />
      ) : !reportLoaded ? (
        <EmptyState
          title="No verification report"
          description="Start the Codewise host and retry."
          action={<Button onClick={onReload}>Try again</Button>}
        />
      ) : (
        <>
          <div
            className={cn(
              "flex flex-wrap items-center gap-3 rounded-xl border px-4 py-3",
              hasFailures
                ? "border-amber/30 bg-amber/10"
                : "border-brand/30 bg-brand/5",
            )}
          >
            <span
              className={cn(
                "grid size-8 place-items-center rounded-full",
                hasFailures
                  ? "bg-amber/15 text-amber"
                  : "bg-brand/15 text-brand",
              )}
            >
              {hasFailures ? (
                <ShieldAlert aria-hidden="true" className="size-4" />
              ) : (
                <ShieldCheck aria-hidden="true" className="size-4" />
              )}
            </span>
            <div className="min-w-0 flex-1">
              <strong className="block text-[12.5px] font-semibold text-ink">
                {hasFailures ? "Needs attention" : "Model verified"}
              </strong>
              <p className="mt-0.5 text-[10px] text-dim">
                {hasFailures
                  ? "Some checks below use the current model and source hashes."
                  : "The model loads and every check passed."}
              </p>
            </div>
            <Badge
              color={hasFailures ? "warning" : "success"}
              variant="soft"
            >
              {hasFailures ? "Issues found" : "Pass"}
            </Badge>
            <span className="text-[10px] font-semibold text-muted tabular-nums">
              {coveragePercent}% controlled
            </span>
          </div>

          <SectionCard title="Checks">
            <div className="space-y-1.5">
              {checks.map((check) => (
                <div
                  key={check.id}
                  className="flex items-start gap-2.5 rounded-lg bg-soft px-2.5 py-2"
                >
                  <span
                    aria-hidden="true"
                    className={cn(
                      "mt-0.5 grid size-5 shrink-0 place-items-center rounded-full",
                      check.ok
                        ? "bg-brand/15 text-brand"
                        : "bg-amber/15 text-amber",
                    )}
                  >
                    {check.ok ? (
                      <Check aria-hidden="true" className="size-3" />
                    ) : (
                      <X aria-hidden="true" className="size-3" />
                    )}
                  </span>
                  <span className="min-w-0 flex-1">
                    <strong className="block text-[10.5px] font-semibold text-ink">
                      {check.label}
                    </strong>
                    <small className="mt-0.5 block text-[9px] leading-relaxed text-dim">
                      {check.description}
                    </small>
                  </span>
                  {check.href ? (
                    <Link
                      to={check.href}
                      className="inline-flex items-center gap-0.5 text-[9.5px] font-semibold text-brand hover:text-ink"
                    >
                      Open
                      <ChevronRight aria-hidden="true" className="size-3" />
                    </Link>
                  ) : null}
                </div>
              ))}
            </div>
          </SectionCard>

          {summary ? (
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 xl:grid-cols-6">
              <VerifyStat label="Controlled" value={summary.controlled} />
              <VerifyStat label="Drifted" value={summary.drifted} tone="amber" />
              <VerifyStat
                label="Unverified"
                value={summary.unverified}
                tone="violet"
              />
              <VerifyStat
                label="Not registered"
                value={summary.unregistered}
                tone="amber"
              />
              <VerifyStat
                label="Outside model"
                value={summary.unmodeled}
              />
              <VerifyStat label="Ignored" value={summary.ignored} />
            </div>
          ) : null}

          <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
            <span>
              Verification uses the current model, ignore rules and file hashes.
            </span>
            <Link
              to={ROUTES.WORKSPACE.ROOT}
              className="font-semibold text-brand hover:text-ink"
            >
              Back to workspace
            </Link>
          </div>
        </>
      )}
    </div>
  );
}

function VerifyStat({
  label,
  value,
  tone = "default",
}: {
  label: string;
  value: number;
  tone?: "default" | "amber" | "violet";
}) {
  return (
    <div className="rounded-xl border border-line bg-panel p-2.5">
      <p className="text-[8.5px] font-semibold tracking-[0.5px] text-dim uppercase">
        {label}
      </p>
      <b
        className={cn(
          "mt-1.5 block text-[18px] leading-none font-semibold tabular-nums",
          tone === "amber" && "text-amber",
          tone === "violet" && "text-violet",
        )}
      >
        {value.toLocaleString("en-US")}
      </b>
    </div>
  );
}

import { RefreshCw, ShieldCheck } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  Pagination,
  SearchForm,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import type { PagingOptions } from "@/common/model/types/paging";
import type {
  CoverageReportDto,
  SourceFileCoverageDto,
} from "@/modules/shared/application/model/dtos/workspace";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";
import type { CoverageStatusFilter } from "../../utils/format";
import {
  coverageStatus,
  coverageStatusColor,
  coverageStatusDot,
  coverageStatusLabel,
  shortHash,
} from "../../utils/format";

export interface SourceFilesTemplateProps {
  report: CoverageReportDto | null;
  status: CoverageStatusFilter;
  onStatusChange: (status: CoverageStatusFilter) => void;
  counts: Record<CoverageStatusFilter, number>;
  includeIgnored: boolean;
  onIncludeIgnoredChange: (includeIgnored: boolean) => void;
  list: {
    searchTerm: string;
    pagingOptions: PagingOptions;
    items: SourceFileCoverageDto[];
    totalItemsCount: number;
    onSearchSubmit: (value: string) => void;
    onClear: () => void;
    onPageChange: (page: number) => void;
    onPageSizeChange: (size: number) => void;
  };
  loading: boolean;
  errors: ApplicationError[] | null;
  onReload: () => void;
}

export function SourceFilesTemplate({
  report,
  status,
  onStatusChange,
  counts,
  includeIgnored,
  onIncludeIgnoredChange,
  list,
  loading,
  errors,
  onReload,
}: SourceFilesTemplateProps) {
  return (
    <div className="space-y-4">
      <PageHeader
        title="Source files"
        description="What the model expects to control, and whether the files still match."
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
            <span className="text-ink">Source files</span>
          </>
        }
        actions={
          <>
            <button
              type="button"
              aria-pressed={includeIgnored}
              onClick={() => onIncludeIgnoredChange(!includeIgnored)}
              className={cn(
                "inline-flex h-8 items-center rounded-lg border px-2.5 text-[10.5px] font-semibold transition",
                includeIgnored
                  ? "border-brand/40 bg-brand-soft text-brand"
                  : "border-line bg-panel-2 text-muted hover:text-ink",
              )}
            >
              {includeIgnored ? "Showing ignored" : "Show ignored"}
            </button>
            <Button
              size="sm"
              variant="outline"
              loading={loading}
              icon={<RefreshCw aria-hidden="true" className="size-3.5" />}
              onClick={onReload}
            >
              Refresh
            </Button>
            <Link
              to={ROUTES.WORKSPACE.VERIFY}
              className="inline-flex h-8 items-center gap-1.5 rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-ink transition hover:border-brand/40"
            >
              <ShieldCheck aria-hidden="true" className="size-3.5" />
              Verify model
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not read the source file coverage"
          onRetry={onReload}
        />
      ) : null}

      {loading && !report ? (
        <LoadingPanel label="Reading the source file coverage" />
      ) : !report ? (
        <EmptyState
          title="No coverage report"
          description="Start the Codewise host and retry."
          action={<Button onClick={onReload}>Try again</Button>}
        />
      ) : (
        <>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
            {(
              [
                ["controlled", "Controlled"],
                ["drifted", "Drifted"],
                ["unverified", "Unverified"],
                ["unregistered", "Not registered"],
                ["unmodeled", "Outside model"],
                ["ignored", "Ignored"],
              ] as const
            ).map(([key, label]) => (
              <button
                key={key}
                type="button"
                onClick={() => onStatusChange(status === key ? "all" : key)}
                aria-pressed={status === key}
                className={cn(
                  "rounded-xl border bg-panel p-2.5 text-left transition",
                  status === key
                    ? "border-brand/50 bg-brand-soft"
                    : "border-line hover:border-brand/30",
                )}
              >
                <span className="flex items-center gap-1.5 text-[8.5px] font-semibold tracking-[0.5px] text-dim uppercase">
                  <span
                    aria-hidden="true"
                    className={cn(
                      "size-1.5 rounded-full",
                      coverageStatusDot(key),
                    )}
                  />
                  {label}
                </span>
                <b className="mt-1.5 block text-[18px] leading-none font-semibold tabular-nums">
                  {counts[key].toLocaleString("en-US")}
                </b>
              </button>
            ))}
          </div>

          {report.summary.architectureMismatches > 0 ? (
            <div className="flex items-start gap-2 rounded-xl border border-amber/30 bg-amber/10 px-3 py-2.5 text-[10px] text-amber">
              <span className="mt-0.5 font-semibold">
                {report.summary.architectureMismatches} registered
              </span>
              <span>
                paths no longer match their component type's path template.
              </span>
            </div>
          ) : null}

          <SectionCard bodyClassName="p-0" className="overflow-hidden">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-line bg-soft px-2.5 py-2">
              <span className="text-[10px] text-dim">
                {status === "all"
                  ? `${counts.all.toLocaleString("en-US")} files in this view`
                  : `${counts[status].toLocaleString("en-US")} ${
                      coverageStatusLabel(status) === "Outside model"
                        ? "unmodeled"
                        : coverageStatusLabel(status).toLowerCase()
                    } files`}
              </span>
              <span className="text-[9px] text-dim">
                Coverage is derived from the model, ignore rules and file hashes
              </span>
            </div>

            <div className="p-2.5">
              <SearchForm
                searchTerm={list.searchTerm}
                onSubmit={list.onSearchSubmit}
                placeholder="Search paths or owners."
                showSubmitButton={false}
                showClearButton
                onClear={list.onClear}
                pageSize={list.pagingOptions.pageSize}
                onPageSizeChange={list.onPageSizeChange}
                showPageSize
              />
            </div>

            {list.items.length === 0 ? (
              <p className="py-8 text-center text-[10.5px] text-dim">
                {list.searchTerm
                  ? `No file matches "${list.searchTerm}".`
                  : "No files in this status."}
              </p>
            ) : (
              <div>
                {list.items.map((file) => (
                  <SourceFileRow
                    key={file.path}
                    file={file}
                  />
                ))}
              </div>
            )}

            <div className="border-t border-line/60 px-2.5 py-2">
              <Pagination
                currentPage={list.pagingOptions.pageIndex ?? 1}
                pageSize={list.pagingOptions.pageSize ?? 10}
                totalItemsCount={list.totalItemsCount}
                onPageChange={list.onPageChange}
              />
            </div>
          </SectionCard>

          <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
            <span>
              {report.summary.controlled.toLocaleString("en-US")} controlled ·{" "}
              {report.summary.expected.toLocaleString("en-US")} expected ·{" "}
              {report.summary.totalFiles.toLocaleString("en-US")} in scope
            </span>
            <span>
              {includeIgnored ? "Ignored files included" : "Ignored files excluded"}
            </span>
          </div>
        </>
      )}
    </div>
  );
}

function SourceFileRow({ file }: { file: SourceFileCoverageDto }) {
  const status = coverageStatus(file.status, file.expected);
  const owner = file.componentTypeName
    ? `${file.componentTypeName} · ${file.layerName ?? "?"} · ${
        file.moduleName ?? "?"
      }`
    : "Outside the model";
  const canOpen =
    Boolean(file.moduleId) && Boolean(file.componentId);

  return (
    <div className="flex items-start gap-3 border-t border-line/60 px-2.5 py-2.5">
      <span
        aria-hidden="true"
        className={cn(
          "mt-1.5 size-1.5 shrink-0 rounded-full",
          coverageStatusDot(status),
        )}
      />
      <span className="min-w-0 flex-1">
        {canOpen ? (
          <Link
            to={`/development/${encodeURIComponent(
              file.moduleId!,
            )}/${encodeURIComponent(file.componentId!)}`}
            className="block break-all font-mono text-[10px] text-ink/85 hover:text-brand"
          >
            {file.path}
          </Link>
        ) : (
          <span className="block break-all font-mono text-[10px] text-ink/85">
            {file.path}
          </span>
        )}
        <small className="mt-0.5 block truncate text-[9px] text-dim">
          {owner}
          {file.ignored ? " · ignored by rule" : ""}
        </small>
      </span>
      {file.matchesTypePath === false ? (
        <Badge color="warning" variant="outline" size="xs">
          path mismatch
        </Badge>
      ) : null}
      <code
        className="hidden font-mono text-[8.5px] text-dim md:block"
        title={`stored ${file.storedSha256 ?? "-"} / actual ${
          file.actualSha256 ?? "-"
        }`}
      >
        {shortHash(file.actualSha256 ?? file.storedSha256)}
      </code>
      <Badge color={coverageStatusColor(status)} size="xs">
        {coverageStatusLabel(status)}
      </Badge>
    </div>
  );
}

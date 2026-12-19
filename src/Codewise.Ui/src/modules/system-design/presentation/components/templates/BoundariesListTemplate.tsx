import { Search } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import { cn } from "@/modules/shared/presentation/utils/cn";
import {
  Badge,
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  PageSizeSelector,
  Pagination,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import { CreateBoundaryDialog } from "../organisms/CreateBoundaryDialog";
import type { CreateBoundaryFormInput } from "../organisms/CreateBoundaryDialog";
import { boundaryHref } from "../../utils/format";
import type { BoundaryListRow } from "../../hooks/useBoundariesListLogic";

export interface BoundariesListTemplateProps {
  rows: BoundaryListRow[];
  totalCount: number;
  allCount: number;
  pageIndex: number;
  pageSize: number;
  searchTerm: string;
  onSearchTermChange: (term: string) => void;
  onPageChange: (page: number) => void;
  onPageSizeChange: (size: number) => void;
  creating: boolean;
  setCreating: (creating: boolean) => void;
  saving: boolean;
  creationError: ApplicationError[] | null;
  onCreateBoundary: (input: CreateBoundaryFormInput) => Promise<boolean>;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function BoundariesListTemplate({
  rows,
  totalCount,
  allCount,
  pageIndex,
  pageSize,
  searchTerm,
  onSearchTermChange,
  onPageChange,
  onPageSizeChange,
  creating,
  setCreating,
  saving,
  creationError,
  onCreateBoundary,
  loading,
  modelLoaded,
  errors,
}: BoundariesListTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the boundaries" />;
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
        description="The product boundary catalog — ownership areas every module places its components in."
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to="/system" className="hover:text-ink">
              System Design
            </Link>
            <span>/</span>
            <span className="text-ink">Boundaries</span>
          </>
        }
        actions={
          <>
            <label className="relative">
              <Search
                aria-hidden="true"
                className="pointer-events-none absolute left-2.5 top-1/2 size-3.5 -translate-y-1/2 text-dim"
              />
              <input
                type="search"
                value={searchTerm}
                onChange={(event) => onSearchTermChange(event.target.value)}
                placeholder="Search boundaries…"
                aria-label="Search boundaries"
                className="h-8 w-48 rounded-full border border-line bg-panel-2 pl-8 pr-3 text-[10.5px] text-ink placeholder:text-dim focus:border-brand/50 focus:outline-none"
              />
            </label>
            <Button size="sm" onClick={() => setCreating(true)}>
              + New boundary
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the model" />
      ) : null}

      <SectionCard bodyClassName="p-0" className="overflow-hidden">
        <div className="mod-band flex flex-wrap items-center gap-2.5 border-b border-line bg-soft px-2.5 py-2">
          <span aria-hidden="true" className="size-1.5 rounded-full bg-brand" />
          <strong className="text-[11.5px] font-semibold text-ink">
            Product boundaries
          </strong>
          <span className="text-[9px] text-dim">
            {totalCount === allCount
              ? `${allCount} boundaries`
              : `${totalCount} of ${allCount} boundaries`}
          </span>
          <span className="ml-auto text-[9px] text-dim">
            Boundaries are product-level; modules only place components in them.
          </span>
        </div>

        <div>
          {rows.length === 0 ? (
            <p className="py-6 text-center text-[10.5px] text-dim">
              {searchTerm
                ? `No boundary matches “${searchTerm}”.`
                : "The boundary catalog is empty."}
            </p>
          ) : (
            rows.map((row) => {
              return (
                <Link
                  key={row.id}
                  to={boundaryHref(row.id)}
                  className={cn(
                    "flex items-center gap-2.5 border-b border-line/60 px-2.5 py-2 transition last:border-b-0 hover:bg-soft-2",
                    row.reserved &&
                      "border-l-2 border-l-amber/40 bg-soft/60 hover:bg-soft",
                  )}
                >
                  <span
                    className={cn(
                      "grid size-5 shrink-0 place-items-center rounded-md",
                      row.reserved
                        ? "bg-amber/10 text-amber"
                        : "bg-brand-soft text-brand",
                    )}
                  >
                    <span
                      className={cn(
                        "size-1.5 rounded-full bg-current",
                        row.reserved && "rounded-none",
                      )}
                    />
                  </span>
                  <span className="min-w-0 flex-1">
                    <strong
                      className={cn(
                        "block truncate text-[11px] font-semibold",
                        row.reserved ? "text-muted" : "text-ink",
                      )}
                    >
                      {row.name}
                    </strong>
                    <small className="mt-0.5 block truncate text-[9px] text-dim">
                      {row.dependenciesText}
                    </small>
                  </span>
                  {row.reserved ? (
                    <Badge color="warning" variant="soft" size="xs">
                      implicit
                    </Badge>
                  ) : row.moduleCount > 0 ? (
                    <Badge color="info" variant="soft" size="xs">
                      {row.moduleCount}{" "}
                      {row.moduleCount === 1 ? "module" : "modules"}
                    </Badge>
                  ) : null}
                  <span aria-hidden="true" className="text-dim">
                    →
                  </span>
                </Link>
              );
            })
          )}
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2 border-t border-line/60 px-2.5 py-2">
          <PageSizeSelector
            pageSize={pageSize}
            onPageSizeChange={onPageSizeChange}
            disabled={totalCount === 0}
          />
          <Pagination
            currentPage={pageIndex}
            pageSize={pageSize}
            totalItemsCount={totalCount}
            onPageChange={onPageChange}
          />
        </div>
      </SectionCard>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          {totalCount === allCount
            ? `${allCount} boundaries · page ${pageIndex}`
            : `${totalCount} of ${allCount} boundaries · page ${pageIndex}`}
        </span>
        <span>
          {searchTerm
            ? `Filtered by “${searchTerm}”`
            : "Each boundary links to the modules that use it"}
        </span>
      </div>

      {creating ? (
        <CreateBoundaryDialog
          onClose={() => setCreating(false)}
          saving={saving}
          errors={creationError}
          onSubmit={onCreateBoundary}
        />
      ) : null}
    </div>
  );
}

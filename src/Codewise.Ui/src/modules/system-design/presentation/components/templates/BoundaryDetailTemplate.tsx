import type { ReactNode } from "react";
import { ChevronRight, Pencil } from "lucide-react";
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
import { SpecificationEditor } from "@/modules/shared/presentation/components/ui";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  BoundaryDetailsDto,
  BoundaryDto,
} from "@/modules/software-architecture";
import type {
  FieldErrors,
  UseFormHandleSubmit,
  UseFormRegister,
} from "react-hook-form";
import type { UpdateBoundaryRequest } from "@/modules/software-architecture";
import type { PagingOptions } from "@/common/model/types/paging";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { moduleHrefForSoftware } from "../../utils/format";
import type { BoundaryTab } from "../../hooks/useBoundaryDetailLogic";

interface BoundaryUsageRow {
  id: string;
  name: string;
  componentTypeName: string;
  layerName: string;
  moduleId: string;
  moduleName: string;
}

export interface BoundaryDetailTemplateProps {
  boundaryId: string;
  boundary: BoundaryDto | null;
  boundaries: BoundaryDto[];
  details: BoundaryDetailsDto | null;
  detailsLoading: boolean;
  detailsError: ApplicationError[] | null;
  saveError: ApplicationError[] | null;
  boundaryForm: {
    register: UseFormRegister<UpdateBoundaryRequest>;
    handleSubmit: UseFormHandleSubmit<UpdateBoundaryRequest>;
    errors: FieldErrors<UpdateBoundaryRequest>;
  };
  onBoundarySubmit: () => void;
  savingBoundary: boolean;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationError: ApplicationError[] | null;
  specificationSaveError: ApplicationError[] | null;
  saveSpecification: (input: UpdateSpecificationRequest) => Promise<boolean>;
  savingSpecification: boolean;
  usedBy: BoundaryUsageRow[];
  usedByModules: Array<{ id: string; name: string; count: number }>;
  usedByList: {
    searchTerm: string;
    pagingOptions: PagingOptions;
    items: BoundaryUsageRow[];
    totalItemsCount: number;
    setSearchTerm: (value: string) => void;
    onPageChange: (page: number) => void;
    onPageSizeChange: (size: number) => void;
  };
  tab: BoundaryTab;
  onTabChange: (tab: BoundaryTab) => void;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function BoundaryDetailTemplate({
  boundaryId,
  boundary,
  boundaries,
  details,
  detailsLoading,
  detailsError,
  saveError,
  boundaryForm,
  onBoundarySubmit,
  savingBoundary,
  editing,
  setEditing,
  specification,
  specificationLoading,
  specificationError,
  specificationSaveError,
  saveSpecification,
  savingSpecification,
  usedBy,
  usedByModules,
  usedByList,
  tab,
  onTabChange,
  loading,
  modelLoaded,
  errors,
}: BoundaryDetailTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the boundary" />;
  }

  if (modelLoaded && !boundary) {
    return (
      <EmptyState
        title="Boundary not found"
        description={`No boundary with the id “${boundaryId}” exists in the product catalog.`}
        action={
          <Link
            to="/system/boundaries"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to boundaries
          </Link>
        }
      />
    );
  }

  if (!boundary) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
      />
    );
  }

  const dependencies = details
    ? details.effectiveDependencies
    : boundary.dependencies;
  const reserved =
    boundary.id === "shared" || boundary.id === "composition";

  return (
    <div className="space-y-4">
      <PageHeader
        title={boundary.name}
        description={`${usedByModules.length} ${
          usedByModules.length === 1 ? "module" : "modules"
        } · ${usedBy.length} components use this boundary.`}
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
            <Link to="/system/boundaries" className="hover:text-ink">
              Boundaries
            </Link>
            <span>/</span>
            <span className="text-ink">{boundary.name}</span>
          </>
        }
        actions={
          <>
            {reserved ? (
              <Badge color="warning" variant="outline" size="sm">
                Implicit in every module
              </Badge>
            ) : !editing ? (
              <Button
                variant="ghost"
                size="sm"
                icon={<Pencil aria-hidden="true" className="size-3.5" />}
                onClick={() => {
                  onTabChange("general");
                  setEditing(true);
                }}
              >
                Update
              </Button>
            ) : null}
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the model" />
      ) : null}
      {detailsError ? (
        <ErrorAlert
          errors={detailsError}
          title="Could not read the boundary"
        />
      ) : null}
      {saveError ? (
        <ErrorAlert errors={saveError} title="The change was not saved" />
      ) : null}

      <div className="grid items-start gap-3 lg:grid-cols-[1.55fr_1fr]">
        <section>
          <div
            role="tablist"
            aria-label="Boundary sections"
            className="flex gap-4 border-b border-line px-1 text-[10px]"
          >
            {(
              [
                { id: "general", label: "General" },
                { id: "specification", label: "Specification" },
                { id: "capabilities", label: `Used by ${usedBy.length}` },
              ] as const
            ).map((item) => (
              <button
                key={item.id}
                type="button"
                role="tab"
                aria-selected={tab === item.id}
                onClick={() => onTabChange(item.id)}
                className={cn(
                  "-mb-px border-b-2 px-1 py-2.5 font-semibold transition",
                  tab === item.id
                    ? "border-brand text-ink"
                    : "border-transparent text-dim hover:text-muted",
                )}
              >
                {item.label}
              </button>
            ))}
          </div>

          <div className="rounded-b-xl border border-t-0 border-line bg-panel p-4">
            {tab === "general" ? (
              <GeneralTab
                boundary={boundary}
                boundaries={boundaries}
                details={details}
                dependencies={dependencies}
                usedByModules={usedByModules}
                usedByCount={usedBy.length}
                editing={editing}
                setEditing={setEditing}
                boundaryForm={boundaryForm}
                onBoundarySubmit={onBoundarySubmit}
                savingBoundary={savingBoundary}
                detailsLoading={detailsLoading}
              />
            ) : null}

            {tab === "specification" ? (
              <SpecificationEditor
                document={specification}
                loading={specificationLoading}
                errors={specificationError}
                saving={savingSpecification}
                saveError={specificationSaveError}
                onSave={saveSpecification}
              />
            ) : null}

            {tab === "capabilities" ? (
              <p className="rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
                Capabilities fill slots, not boundaries — see the capability type
                pages. The right panel lists the components that depend on this
                boundary.
              </p>
            ) : null}
          </div>
        </section>

        <SectionCard
          title="Used by"
          actions={
            <Badge color="ghost" variant="outline">
              {usedBy.length}
            </Badge>
          }
        >
          <SearchForm
            searchTerm={usedByList.searchTerm}
            onSubmit={usedByList.setSearchTerm}
            placeholder="Search components…"
            showSubmitButton={false}
            showClearButton
            onClear={() => usedByList.setSearchTerm("")}
            pageSize={usedByList.pagingOptions.pageSize}
            onPageSizeChange={usedByList.onPageSizeChange}
            showPageSize
            className="mb-2"
          />

          {usedByList.items.length === 0 ? (
            <p className="py-3 text-center text-[10.5px] text-dim">
              {usedByList.searchTerm
                ? "No component matches the search."
                : "No components depend on this boundary yet."}
            </p>
          ) : (
            <div className="space-y-1">
              {usedByList.items.map((component) => (
                <Link
                  key={`${component.moduleId}/${component.id}`}
                  to={`/development/${encodeURIComponent(component.moduleId)}/${encodeURIComponent(component.id)}`}
                  className="flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 transition hover:bg-soft-2"
                >
                  <span
                    aria-hidden="true"
                    className="size-1.5 shrink-0 rounded-full bg-brand"
                  />
                  <span className="min-w-0 flex-1">
                    <strong className="block truncate text-[11px] font-semibold">
                      {component.name}
                    </strong>
                    <small className="mt-0.5 block truncate text-[9px] text-dim">
                      {component.moduleName} · {component.componentTypeName} ·{" "}
                      {component.layerName} layer
                    </small>
                  </span>
                  <ChevronRight
                    aria-hidden="true"
                    className="size-3.5 shrink-0 text-dim"
                  />
                </Link>
              ))}
            </div>
          )}

          <div className="mt-2">
            <Pagination
              currentPage={usedByList.pagingOptions.pageIndex ?? 1}
              pageSize={usedByList.pagingOptions.pageSize ?? 10}
              totalItemsCount={usedByList.totalItemsCount}
              onPageChange={usedByList.onPageChange}
            />
          </div>
        </SectionCard>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>{boundaryId}</span>
        <span>Boundaries are product-level; modules only place components in them</span>
      </div>
    </div>
  );
}

function GeneralTab({
  boundary,
  boundaries,
  details,
  dependencies,
  usedByModules,
  usedByCount,
  editing,
  setEditing,
  boundaryForm,
  onBoundarySubmit,
  savingBoundary,
  detailsLoading,
}: {
  boundary: BoundaryDto;
  boundaries: BoundaryDto[];
  details: BoundaryDetailsDto | null;
  dependencies: Array<{ id: string; name: string }>;
  usedByModules: Array<{ id: string; name: string; count: number }>;
  usedByCount: number;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  boundaryForm: BoundaryDetailTemplateProps["boundaryForm"];
  onBoundarySubmit: () => void;
  savingBoundary: boolean;
  detailsLoading: boolean;
}) {
  if (detailsLoading || !details) {
    return <LoadingPanel label="Reading the boundary" className="min-h-24" />;
  }

  const others = boundaries.filter(
    (item) =>
      item.id !== boundary.id &&
      item.id !== "shared" &&
      item.id !== "composition",
  );

  if (editing) {
    return (
      <form onSubmit={(event) => void event.preventDefault()}>
        <div className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
          <div>
            <label
              htmlFor="boundary-name"
              className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Name
            </label>
            <input
              id="boundary-name"
              type="text"
              {...boundaryForm.register("name")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
            />
            {boundaryForm.errors.name ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {boundaryForm.errors.name.message}
              </p>
            ) : null}
          </div>
        </div>

        <div className="mt-4">
          <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
            Dependencies
          </p>
          <div className="flex flex-wrap gap-2">
            {others.map((other) => (
              <label
                key={other.id}
                className="flex items-center gap-1.5 rounded-lg bg-soft px-2 py-1 text-[10px] text-muted"
              >
                <input
                  type="checkbox"
                  value={other.id}
                  {...boundaryForm.register("dependencies")}
                  className="size-3 accent-[color:var(--cw-accent)]"
                />
                {other.name}
              </label>
            ))}
            {others.length === 0 ? (
              <span className="text-[9.5px] text-dim">
                No other boundaries in the catalog.
              </span>
            ) : null}
          </div>
        </div>

        <div className="mt-4 flex gap-2">
          <Button
            size="sm"
            loading={savingBoundary}
            onClick={() => void onBoundarySubmit()}
          >
            Save changes
          </Button>
          <Button size="sm" variant="outline" onClick={() => setEditing(false)}>
            Cancel
          </Button>
        </div>
      </form>
    );
  }

  return (
    <>
      <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
        <Field label="Boundary ID">
          <code className="font-mono text-[10.5px] text-ink/80">
            {boundary.id}
          </code>
        </Field>
        <Field label="Name">
          <strong className="font-semibold">{details.name}</strong>
        </Field>
        <Field label="Parent boundary">
          {details.parentBoundaryId ? (
            <code className="font-mono text-[10px] text-ink/70">
              {details.parentBoundaryId}
            </code>
          ) : (
            <span className="text-dim">None</span>
          )}
        </Field>
        <Field label="Used by">
          <span>{usedByCount}</span>
        </Field>
        <Field label="Modules">
          {usedByModules.length === 0 ? (
            <span className="text-dim">No module uses this boundary yet</span>
          ) : (
            <span className="flex flex-wrap gap-1.5">
              {usedByModules.map((module) => (
                <Link
                  key={module.id}
                  to={moduleHrefForSoftware(module.id)}
                  className="inline-flex items-center gap-1 rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9.5px] font-semibold text-brand hover:text-ink"
                  title={`${module.name} uses this boundary in ${module.count} component(s)`}
                >
                  {module.name}
                  <span className="text-dim">({module.count})</span>
                </Link>
              ))}
            </span>
          )}
        </Field>
      </dl>

      <div className="mt-4">
        <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Dependencies
        </p>
        <div className="flex flex-wrap gap-1.5">
          {dependencies.length === 0 ? (
            <span className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9px] text-muted">
              None
            </span>
          ) : (
            dependencies.map((dependency) => (
              <span
                key={dependency.id}
                className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9px] text-muted"
              >
                {dependency.name}
              </span>
            ))
          )}
        </div>
      </div>

      <p className="mt-4 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
        Components may only depend on boundaries listed here.
      </p>
    </>
  );
}

function Field({
  label,
  children,
}: {
  label: string;
  children: ReactNode;
}) {
  return (
    <div>
      <dt className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
        {label}
      </dt>
      <dd className="mt-1 text-[11px] text-muted">{children}</dd>
    </div>
  );
}

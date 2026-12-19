import { Link } from "react-router-dom";

import type { PagingOptions } from "@/common/model/types/paging";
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
} from "@/modules/shared/presentation/components/ui";
import type { DevelopmentComponentItem } from "../../../application/services/development-model";
import type {
  ComponentFilters,
  FilterOption,
} from "../../hooks/useModuleComponentsLogic";
import {
  componentHref,
  moduleCapabilitiesHref,
} from "../../utils/format";

export interface ModuleComponentsTemplateProps {
  moduleId: string;
  moduleName: string;
  totalComponents: number;
  componentTypeCount: number;
  layerCount: number;
  filters: ComponentFilters;
  componentTypeOptions: FilterOption[];
  boundaryOptions: FilterOption[];
  layerOptions: FilterOption[];
  onFilterChange: (patch: Partial<ComponentFilters>) => void;
  onClearFilters: () => void;
  list: {
    searchTerm: string;
    pagingOptions: PagingOptions;
    items: DevelopmentComponentItem[];
    totalItemsCount: number;
    onSearchChange: (value: string) => void;
    onSearchSubmit: (value: string) => void;
    onClearSearch: () => void;
    onPageChange: (page: number) => void;
  };
  loading: boolean;
  modelLoaded: boolean;
  moduleFound: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
}

function FilterSelect({
  label,
  value,
  options,
  onChange,
}: {
  label: string;
  value: string;
  options: FilterOption[];
  onChange: (value: string) => void;
}) {
  return (
    <label className="flex items-center gap-1.5 text-[9.5px] font-semibold text-dim">
      <span>{label}</span>
      <select
        aria-label={label}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className="h-7 rounded-lg border border-line bg-panel-2 px-1.5 text-[10px] font-medium text-muted focus:border-brand/60 focus:outline-none"
      >
        <option value="all">All</option>
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </label>
  );
}

export function ModuleComponentsTemplate({
  moduleId,
  moduleName,
  totalComponents,
  componentTypeCount,
  layerCount,
  filters,
  componentTypeOptions,
  boundaryOptions,
  layerOptions,
  onFilterChange,
  onClearFilters,
  list,
  loading,
  modelLoaded,
  moduleFound,
  errors,
  onRetry,
}: ModuleComponentsTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the module" />;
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

  if (!moduleFound) {
    return (
      <EmptyState
        title="Module not found"
        description={`No module with the id “${moduleId}” exists in this workspace.`}
        action={
          <Link
            to="/development"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[10.5px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to Development
          </Link>
        }
      />
    );
  }

  const pageIndex = list.pagingOptions.pageIndex ?? 1;
  const pageSize = list.pagingOptions.pageSize ?? 10;
  const from =
    list.totalItemsCount === 0 ? 0 : (pageIndex - 1) * pageSize + 1;
  const to = Math.min(list.totalItemsCount, pageIndex * pageSize);
  const hasActiveFilters =
    list.searchTerm.trim() !== "" ||
    filters.componentType !== "all" ||
    filters.boundary !== "all" ||
    filters.layer !== "all";

  return (
    <div className="space-y-4">
      <PageHeader
        title={`${moduleName} · Components`}
        description={`${totalComponents} components · ${componentTypeCount} component types · ${layerCount} layers`}
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to="/development" className="hover:text-ink">
              Development
            </Link>
            <span>/</span>
            <span>{moduleName}</span>
            <span>/</span>
            <span className="text-ink">Components</span>
          </>
        }
        actions={
          <>
            <Link
              to="/development"
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
            >
              ← Development
            </Link>
            <Link
              to={moduleCapabilitiesHref(moduleId)}
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
            >
              Capabilities →
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the module components"
          onRetry={onRetry}
        />
      ) : null}

      <div className="rounded-xl border border-line bg-panel p-3">
        <SearchForm
          searchTerm={list.searchTerm}
          onSearchChange={list.onSearchChange}
          onSubmit={list.onSearchSubmit}
          placeholder="Search by component name, id, component type, boundary, or layer…"
          showSubmitButton={false}
          showClearButton
          onClear={list.onClearSearch}
        />
        <div className="mt-2.5 flex flex-wrap items-center gap-2">
          <FilterSelect
            label="Component type"
            value={filters.componentType}
            options={componentTypeOptions}
            onChange={(value) => onFilterChange({ componentType: value })}
          />
          <FilterSelect
            label="Boundary"
            value={filters.boundary}
            options={boundaryOptions}
            onChange={(value) => onFilterChange({ boundary: value })}
          />
          <FilterSelect
            label="Layer"
            value={filters.layer}
            options={layerOptions}
            onChange={(value) => onFilterChange({ layer: value })}
          />
          <button
            type="button"
            onClick={onClearFilters}
            className="ml-auto text-[9.5px] text-dim transition hover:text-ink"
          >
            Clear all
          </button>
        </div>
      </div>

      <div className="text-[9.5px] text-dim">
        Showing {from}–{to} of {list.totalItemsCount} components
      </div>

      {list.totalItemsCount === 0 ? (
        hasActiveFilters ? (
          <EmptyState
            title="No components match"
            description="Nothing matches the current search and filters."
            action={
              <Button size="sm" variant="outline" onClick={onClearFilters}>
                Clear filters
              </Button>
            }
          />
        ) : (
          <EmptyState
            title="No components yet"
            description="This module has no components registered in its layers and component types."
          />
        )
      ) : (
        <div className="overflow-hidden rounded-xl border border-line bg-panel">
          <div className="hidden gap-3 border-b border-line/60 bg-soft px-3 py-2 text-[8.5px] font-bold tracking-[0.7px] text-dim uppercase md:grid md:grid-cols-[1.55fr_1fr_1fr_.8fr]">
            <span>Component</span>
            <span>Component type</span>
            <span>Boundary</span>
            <span>Layer</span>
          </div>

          {list.items.map((item) => (
            <Link
              key={`${item.layerId}/${item.componentTypeId}/${item.component.id}`}
              to={componentHref(
                moduleId,
                item.layerId,
                item.componentTypeId,
                item.component.id,
              )}
              className="grid grid-cols-1 gap-2 border-t border-line/60 px-3 py-2.5 transition first:border-t-0 hover:bg-soft-2 md:grid-cols-[1.55fr_1fr_1fr_.8fr] md:items-center md:gap-3"
            >
              <span className="min-w-0">
                <strong className="block truncate text-[10.5px] font-semibold">
                  {item.component.name}
                </strong>
                <code className="mt-0.5 block truncate font-mono text-[8px] text-dim">
                  id: {item.component.id}
                </code>
              </span>
              <span>
                <Badge color="info" variant="soft" size="xs">
                  {item.componentTypeName}
                </Badge>
              </span>
              <span>
                <Badge color="secondary" variant="soft" size="xs">
                  {item.component.boundary.name}
                </Badge>
              </span>
              <span className="truncate font-mono text-[9px] text-dim">
                {item.layerName}
              </span>
            </Link>
          ))}
        </div>
      )}

      {list.totalItemsCount > 0 ? (
        <Pagination
          currentPage={pageIndex}
          pageSize={pageSize}
          totalItemsCount={list.totalItemsCount}
          onPageChange={list.onPageChange}
        />
      ) : null}

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>Search covers name, id, component type, boundary and layer</span>
        <span>Click a row to open the component page</span>
      </div>
    </div>
  );
}

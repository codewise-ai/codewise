import { ChevronRight } from "lucide-react";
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
import type { DevelopmentCapabilityItem } from "../../../application/services/development-model";
import type {
  CapabilityFilters,
} from "../../hooks/useModuleCapabilitiesLogic";
import type { FilterOption } from "../../hooks/useModuleComponentsLogic";
import {
  capabilityFolderHref,
  moduleComponentsHref,
} from "../../utils/format";

export interface ModuleCapabilitiesTemplateProps {
  moduleId: string;
  moduleName: string;
  totalCapabilities: number;
  capabilityTypeCount: number;
  filters: CapabilityFilters;
  capabilityTypeOptions: FilterOption[];
  boundaryOptions: FilterOption[];
  componentTypeOptions: FilterOption[];
  onFilterChange: (patch: Partial<CapabilityFilters>) => void;
  onClearFilters: () => void;
  list: {
    searchTerm: string;
    pagingOptions: PagingOptions;
    items: DevelopmentCapabilityItem[];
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

export function ModuleCapabilitiesTemplate({
  moduleId,
  moduleName,
  totalCapabilities,
  capabilityTypeCount,
  filters,
  capabilityTypeOptions,
  boundaryOptions,
  componentTypeOptions,
  onFilterChange,
  onClearFilters,
  list,
  loading,
  modelLoaded,
  moduleFound,
  errors,
  onRetry,
}: ModuleCapabilitiesTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the module capabilities" />;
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
    filters.capabilityType !== "all" ||
    filters.boundary !== "all" ||
    filters.componentType !== "all";

  return (
    <div className="space-y-4">
      <PageHeader
        title={`${moduleName} · Capabilities`}
        description={`${totalCapabilities} capabilities · ${capabilityTypeCount} capability types`}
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
            <span className="text-ink">Capabilities</span>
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
              to={moduleComponentsHref(moduleId)}
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
            >
              Components →
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the module capabilities"
          onRetry={onRetry}
        />
      ) : null}

      <div className="rounded-xl border border-line bg-panel p-3">
        <SearchForm
          searchTerm={list.searchTerm}
          onSearchChange={list.onSearchChange}
          onSubmit={list.onSearchSubmit}
          placeholder="Search by capability, capability type, component name/id, boundary, or file path…"
          showSubmitButton={false}
          showClearButton
          onClear={list.onClearSearch}
        />
        <div className="mt-2.5 flex flex-wrap items-center gap-2">
          <FilterSelect
            label="Capability type"
            value={filters.capabilityType}
            options={capabilityTypeOptions}
            onChange={(value) => onFilterChange({ capabilityType: value })}
          />
          <FilterSelect
            label="Boundary"
            value={filters.boundary}
            options={boundaryOptions}
            onChange={(value) => onFilterChange({ boundary: value })}
          />
          <FilterSelect
            label="Component type"
            value={filters.componentType}
            options={componentTypeOptions}
            onChange={(value) => onFilterChange({ componentType: value })}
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
        Showing {from}–{to} of {list.totalItemsCount} capabilities
      </div>

      {list.totalItemsCount === 0 ? (
        hasActiveFilters ? (
          <EmptyState
            title="No capabilities match"
            description="Nothing matches the current search and filters."
            action={
              <Button size="sm" variant="outline" onClick={onClearFilters}>
                Clear filters
              </Button>
            }
          />
        ) : (
          <EmptyState
            title="No capabilities yet"
            description="This module has no capabilities declared on its capability types."
          />
        )
      ) : (
        <div className="overflow-hidden rounded-xl border border-line bg-panel">
          <div className="hidden gap-3 border-b border-line/60 bg-soft px-3 py-2 text-[8.5px] font-bold tracking-[0.7px] text-dim uppercase md:grid md:grid-cols-[1.75fr_1fr_.8fr_18px] md:items-center">
            <span>Capability</span>
            <span>Capability type</span>
            <span>Components</span>
            <span />
          </div>

          {list.items.map((item) => (
            <Link
              key={`${item.capabilityTypeId}/${item.capabilityId}`}
              to={capabilityFolderHref(
                moduleId,
                item.capabilityTypeId,
                item.capabilityId,
              )}
              className="grid grid-cols-1 gap-2 border-t border-line/60 px-3 py-2.5 transition first:border-t-0 hover:bg-soft-2 md:grid-cols-[1.75fr_1fr_.8fr_18px] md:items-center md:gap-3"
            >
              <span className="min-w-0">
                <strong className="block truncate text-[10.5px] font-semibold">
                  {item.name}
                </strong>
              </span>
              <span>
                <Badge color="secondary" variant="soft" size="xs">
                  {item.capabilityTypeName}
                </Badge>
              </span>
              <span className="flex items-baseline gap-1 text-[9.5px] text-dim">
                <b className="text-[12px] font-semibold text-ink">
                  {item.components.length}
                </b>
                {item.components.length === 1 ? "component" : "components"}
              </span>
              <span className="hidden justify-end text-dim md:flex">
                <ChevronRight aria-hidden="true" className="size-3.5" />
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
        <span>
          Search covers capability name, capability type, component name/id,
          boundary and file path
        </span>
        <span>Select a capability to open its folder tree</span>
      </div>
    </div>
  );
}

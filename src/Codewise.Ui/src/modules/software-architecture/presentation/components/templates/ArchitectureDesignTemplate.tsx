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
import type {
  ArchitectureCatalogDto,
  ArchitectureModelDto,
} from "../../../application/model/dtos/architecture-design";
import type { CreateModuleRequest } from "../../../application/model/vms/creation";
import { modelStatistics } from "../../../application/services/architecture-statistics";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { CreateModuleDialog } from "../organisms/CreateModuleDialog";
import { ModuleCard } from "../organisms/ModuleCard";

export interface ArchitectureDesignTemplateProps {
  model: ArchitectureModelDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
  creatingModule: boolean;
  setCreatingModule: (creating: boolean) => void;
  savingModule: boolean;
  moduleCreationError: ApplicationError[] | null;
  architectures: ArchitectureCatalogDto[];
  onCreateModule: (input: CreateModuleRequest) => Promise<boolean>;
}

export function ArchitectureDesignTemplate({
  model,
  loading,
  errors,
  onRetry,
  creatingModule,
  setCreatingModule,
  savingModule,
  moduleCreationError,
  architectures,
  onCreateModule,
}: ArchitectureDesignTemplateProps) {
  const [query, setQuery] = useState("");
  const modules = model?.modules ?? [];
  const needle = query.trim().toLowerCase();
  const filtered = needle
    ? modules.filter(
        (module) =>
          module.name.toLowerCase().includes(needle) ||
          module.id.toLowerCase().includes(needle),
      )
    : modules;
  const stats = modelStatistics(modules);

  return (
    <div className="space-y-4">
      <PageHeader
        title="System Design"
        description="Modules, layers, component types and capability types that shape the system."
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <span className="text-ink">System Design</span>
          </>
        }
        actions={
          <>
            <label className="flex h-[34px] w-[210px] items-center gap-2 rounded-lg border border-line bg-canvas-2 px-2.5 text-dim">
              <Search aria-hidden="true" className="size-3.5 shrink-0" />
              <input
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Search modules."
                aria-label="Search modules"
                className="w-full bg-transparent text-[11px] text-ink outline-none placeholder:text-dim"
              />
            </label>
            <Link
              to={`${ROUTES.SOFTWARE}/boundaries`}
              className="inline-flex h-[34px] items-center rounded-lg border border-line px-2.5 text-[11px] font-semibold text-brand transition hover:border-brand/40 hover:text-ink"
              title="Browse the product boundaries"
            >
              Boundaries →
            </Link>
            <Button size="md" onClick={() => setCreatingModule(true)}>
              + New module
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the architecture model"
          onRetry={onRetry}
        />
      ) : null}

      {loading && !model ? (
        <LoadingPanel label="Reading the architecture model" />
      ) : !model ? (
        <EmptyState
          title="No architecture model"
          description="Start the Codewise host and retry, or enable fixtures."
          action={<Button onClick={onRetry}>Try again</Button>}
        />
      ) : modules.length === 0 ? (
        <EmptyState
          title="No modules yet"
          description="Create the first module to start shaping the architecture."
          action={
            <Button size="sm" onClick={() => setCreatingModule(true)}>
              + New module
            </Button>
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
          <div className="grid gap-2.5 md:grid-cols-2 xl:grid-cols-3">
            {filtered.map((module) => (
              <ModuleCard key={module.id} module={module} />
            ))}
          </div>

          <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
            <span>
              {stats.modules} modules � {stats.layers} layers �{" "}
              {stats.componentTypes} component types ·{" "}
              {stats.capabilityTypes} capability types
            </span>
            <span>A layer opens its own page</span>
          </div>
        </>
      )}

      {creatingModule ? (
        <CreateModuleDialog
          onClose={() => setCreatingModule(false)}
          saving={savingModule}
          errors={moduleCreationError}
          architectures={architectures}
          onSubmit={onCreateModule}
        />
      ) : null}
    </div>
  );
}

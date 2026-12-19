import { ChevronRight, Search } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import type { ModuleDto } from "../../../application/model/dtos/architecture-design";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { capabilityTypeHref } from "../../utils/format";
import { CreateCapabilityTypeDialog } from "../organisms/CreateCapabilityTypeDialog";
import type { CreateCapabilityTypeFormInput } from "../organisms/CreateCapabilityTypeDialog";
import type { CapabilityTypeListRow } from "../../hooks/useCapabilityTypesListLogic";

export interface CapabilityTypesListTemplateProps {
  selectedModule: ModuleDto | null;
  modules: ModuleDto[];
  rows: CapabilityTypeListRow[];
  query: string;
  onQueryChange: (query: string) => void;
  onSwitchModule: (moduleId: string) => void;
  openModuleHref: string | null;
  creating: boolean;
  setCreating: (creating: boolean) => void;
  saving: boolean;
  creationError: ApplicationError[] | null;
  onCreateCapabilityType: (
    input: CreateCapabilityTypeFormInput,
  ) => Promise<boolean>;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function CapabilityTypesListTemplate({
  selectedModule,
  modules,
  rows,
  query,
  onQueryChange,
  onSwitchModule,
  openModuleHref,
  creating,
  setCreating,
  saving,
  creationError,
  onCreateCapabilityType,
  loading,
  modelLoaded,
  errors,
}: CapabilityTypesListTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the capability types" />;
  }

  if (!modelLoaded || !selectedModule) {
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
        title="Capability types"
        description="The slots a module exposes and the capabilities that fill them."
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to="/system" className="hover:text-ink">
              Modules
            </Link>
            <span>/</span>
            <span className="text-ink">Capability types</span>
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
                value={query}
                onChange={(event) => onQueryChange(event.target.value)}
                placeholder="Search capability types…"
                aria-label="Search capability types"
                className="h-8 w-48 rounded-full border border-line bg-panel-2 pl-8 pr-3 text-[10.5px] text-ink placeholder:text-dim focus:border-brand/50 focus:outline-none"
              />
            </label>
            <Button size="sm" onClick={() => setCreating(true)}>
              + New capability type
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the model" />
      ) : null}

      <SectionCard bodyClassName="p-0" className="overflow-hidden">
        <div className="flex flex-wrap items-center gap-2.5 border-b border-line bg-soft px-2.5 py-2">
          <span aria-hidden="true" className="size-1.5 rounded-full bg-brand" />
          <strong className="text-[11.5px] font-semibold text-ink">
            {selectedModule.name}
          </strong>
          <code className="rounded-[5px] border border-line bg-panel-2 px-1.5 py-[1px] font-mono text-[9px] text-dim">
            {selectedModule.id}
          </code>
          <span className="text-[9px] text-dim">
            {selectedModule.capabilityTypes.length} capability types
          </span>
          <div className="ml-auto flex items-center gap-2">
            <label className="flex items-center gap-1.5 text-[10.5px] font-semibold text-brand">
              Switch module
              <select
                value={selectedModule.id}
                onChange={(event) => onSwitchModule(event.target.value)}
                aria-label="Switch module"
                className="h-7 rounded-lg border border-line bg-panel-2 px-1.5 text-[10.5px] text-muted focus:border-brand/60 focus:outline-none"
              >
                {modules.map((module) => (
                  <option key={module.id} value={module.id}>
                    {module.name}
                  </option>
                ))}
              </select>
            </label>
            {openModuleHref ? (
              <Link
                to={openModuleHref}
                className="text-[10.5px] font-semibold text-brand hover:text-ink"
              >
                Open module →
              </Link>
            ) : null}
          </div>
        </div>

        <div>
          {rows.length === 0 ? (
            <p className="py-6 text-center text-[10.5px] text-dim">
              {query
                ? `No capability type matches “${query}”.`
                : "This module has no capability types yet."}
            </p>
          ) : (
            rows.map((row) => (
              <Link
                key={row.id}
                to={capabilityTypeHref(
                  selectedModule.architectureId ?? selectedModule.id,
                  row.id,
                )}
                className="flex items-center gap-2.5 border-b border-line/60 px-2.5 py-2 transition last:border-b-0 hover:bg-soft-2"
              >
                <span className="min-w-0 flex-1">
                  <strong className="block truncate text-[11px] font-semibold">
                    {row.name}
                  </strong>
                  <small className="mt-0.5 block truncate text-[9px] text-dim">
                    {row.slots} slots · {row.capabilities} capabilities fill
                    this type
                  </small>
                </span>
                <span
                  aria-hidden="true"
                  className="flex shrink-0 gap-1"
                >
                  {Array.from({ length: row.slots }).map((_, index) => (
                    <span
                      key={index}
                      className={cn(
                        "grid size-3.5 place-items-center rounded-[4px] font-mono text-[7.5px]",
                        index < row.slotsFilled
                          ? "bg-brand-soft text-brand"
                          : "bg-soft-2 text-dim",
                      )}
                    >
                      {index + 1}
                    </span>
                  ))}
                </span>
                <ChevronRight
                  aria-hidden="true"
                  className="size-3.5 shrink-0 text-dim"
                />
              </Link>
            ))
          )}
        </div>
      </SectionCard>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          {selectedModule.id} · {selectedModule.capabilityTypes.length}{" "}
          capability types
        </span>
        <span>Capability types start empty; open one to see its slots and capabilities</span>
      </div>

      {creating ? (
        <CreateCapabilityTypeDialog
          modules={modules}
          defaultModuleId={selectedModule.id}
          onClose={() => setCreating(false)}
          saving={saving}
          errors={creationError}
          onSubmit={onCreateCapabilityType}
        />
      ) : null}
    </div>
  );
}

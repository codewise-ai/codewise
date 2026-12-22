import { ChevronRight } from "lucide-react";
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
import { CreateLayerDialog } from "../organisms/CreateLayerDialog";
import { BoundaryBindingPanel } from "../organisms/BoundaryBindingPanel";
import type {
  BoundaryBindingDto,
  BoundaryDto,
  ModuleDto,
  UpdateBoundaryBindingRequest,
} from "../../../application/model/dtos/architecture-design";
import type { CreateLayerRequest } from "../../../application/model/vms/creation";
import {
  layerStatistics,
  moduleStatistics,
} from "../../../application/services/architecture-statistics";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import {
  capabilityTypesListHref,
  layerHref,
  layerSubtitle,
} from "../../utils/format";

export interface ModuleDetailTemplateProps {
  moduleId: string;
  module: ModuleDto | null;
  boundaries: BoundaryBindingDto[];
  catalogBoundaries: BoundaryDto[];
  bindingError: ApplicationError[] | null;
  onBindBoundary: (input: {
    bindingId: string;
    name: string;
    targetBoundaryId: string;
  }) => Promise<boolean>;
  onUnbindBoundary: (bindingId: string) => Promise<boolean>;
  onUpdateBoundaryBinding: (
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ) => Promise<boolean>;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
  creatingLayer: boolean;
  setCreatingLayer: (creating: boolean) => void;
  savingLayer: boolean;
  layerCreationError: ApplicationError[] | null;
  onCreateLayer: (input: CreateLayerRequest) => Promise<boolean>;
}

export function ModuleDetailTemplate({
  moduleId,
  module,
  boundaries,
  catalogBoundaries,
  bindingError,
  onBindBoundary,
  onUnbindBoundary,
  onUpdateBoundaryBinding,
  loading,
  modelLoaded,
  errors,
  onRetry,
  creatingLayer,
  setCreatingLayer,
  savingLayer,
  layerCreationError,
  onCreateLayer,
}: ModuleDetailTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the module" />;
  }

  if (modelLoaded && !module) {
    return (
      <EmptyState
        title="Module not found"
        description={`No module with the id “${moduleId}” exists in this workspace.`}
        action={
          <Link
            to={ROUTES.ARCHITECTURE}
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to Modules
          </Link>
        }
      />
    );
  }

  if (!module) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
        action={<Button onClick={onRetry}>Try again</Button>}
      />
    );
  }

  const stats = moduleStatistics(module);

  return (
    <div className="space-y-4">
      <PageHeader
        title={module.name}
        description={`root ${module.rootPath} · ${stats.layers} layers · ${stats.boundaries} boundaries · ${stats.componentTypes} component types · ${stats.capabilityTypes} capability types`}
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to={ROUTES.ARCHITECTURE} className="hover:text-ink">
              Modules
            </Link>
            <span>/</span>
            <span className="text-ink">{module.name}</span>
          </>
        }
        actions={
          <>
            <Button
              variant="ghost"
              size="sm"
              disabled
              title="Module assets arrive with the assets phase"
            >
              Assets →
            </Button>
            <Button
              variant="ghost"
              size="sm"
              icon={undefined}
              onClick={() => setCreatingLayer(true)}
            >
              + New layer
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the module"
          onRetry={onRetry}
        />
      ) : null}

      <div className="grid items-stretch gap-3 lg:grid-cols-[1.55fr_1fr]">
        <SectionCard
          title="Layers"
          className="flex flex-col"
          bodyClassName="flex flex-1 flex-col"
          actions={
            <>
              <Badge color="ghost" variant="outline">
                {module.layers.length}
              </Badge>
              <span
                className="cursor-not-allowed text-dim"
                title="Layer ordering is not enabled in this phase"
              >
                Re-order
              </span>
            </>
          }
        >
          {module.layers.length === 0 ? (
            <p className="py-4 text-center text-[10.5px] text-dim">
              This module has no layers.
            </p>
          ) : (
            module.layers.map((layer, index) => {
              const layerStats = layerStatistics(layer);

              return (
                <Link
                  key={layer.id}
                  to={layerHref(module.architectureId ?? module.id, layer.id)}
                  className="mb-1 flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 transition last:mb-0 hover:bg-soft-2"
                >
                  <span className="w-[18px] shrink-0 font-mono text-[9px] text-dim">
                    {String(index + 1).padStart(2, "0")}
                  </span>
                  <span className="min-w-0 flex-1">
                    <strong className="block truncate text-[11.5px] font-semibold">
                      {layer.name}
                    </strong>
                    <small className="mt-0.5 block truncate text-[9.5px] text-dim">
                      {layerSubtitle(layer)}
                    </small>
                  </span>
                  <span className="shrink-0 rounded bg-soft-2 px-1.5 py-0.5 font-mono text-[9px] text-muted">
                    {layerStats.componentTypes} types
                  </span>
                  <ChevronRight
                    aria-hidden="true"
                    className="size-3.5 shrink-0 text-dim"
                  />
                </Link>
              );
            })
          )}

          <div
            className="mt-auto flex cursor-not-allowed items-center gap-2.5 px-2.5 py-2 text-[10.5px] text-dim opacity-60"
            title="Layer creation is not enabled in this phase"
          >
            <span className="w-[18px] text-center font-mono text-[9px]">+</span>
            Add layer
          </div>
        </SectionCard>

        <div className="grid content-start gap-3">
          <SectionCard
            title="Boundaries"
            actions={
              <Badge color="ghost" variant="outline">
                {boundaries.length}
              </Badge>
            }
          >
            <BoundaryBindingPanel
              boundaries={boundaries}
              catalogBoundaries={catalogBoundaries}
              error={bindingError}
              onBind={onBindBoundary}
              onUpdate={onUpdateBoundaryBinding}
              onUnbind={onUnbindBoundary}
            />
          </SectionCard>

          <SectionCard
            title="Capability types"
            actions={
              <>
                <Badge color="ghost" variant="outline">
                  {module.capabilityTypes.length}
                </Badge>
                <Link
                  to={capabilityTypesListHref(module.architectureId ?? module.id)}
                  className="text-[10.5px] font-semibold text-brand hover:text-ink"
                >
                  + New
                </Link>
              </>
            }
          >
            {module.capabilityTypes.length === 0 ? (
              <p className="py-3 text-center text-[10.5px] text-dim">
                No capability types.
              </p>
            ) : (
              module.capabilityTypes.map((capabilityType) => (
                <Link
                  key={capabilityType.id}
                  to={capabilityTypesListHref(module.architectureId ?? module.id)}
                  className="mb-1 flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 transition last:mb-0 hover:bg-soft-2"
                >
                  <span className="grid size-5 shrink-0 place-items-center rounded-md bg-brand-soft text-brand">
                    <span className="size-1.5 rounded-full bg-current" />
                  </span>
                  <span className="min-w-0 flex-1">
                    <strong className="block truncate text-[11px] font-semibold">
                      {capabilityType.name}
                    </strong>
                    <small className="mt-0.5 block text-[9px] text-dim">
                      {capabilityType.slots.length} slots ·{" "}
                      {capabilityType.capabilities.length} capabilities
                    </small>
                  </span>
                  <ChevronRight
                    aria-hidden="true"
                    className="size-3.5 text-dim"
                  />
                </Link>
              ))
            )}
          </SectionCard>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>{module.id} · stored in the architecture model</span>
        <span>Specification read-only in this phase</span>
      </div>

      {creatingLayer ? (
        <CreateLayerDialog
          onClose={() => setCreatingLayer(false)}
          saving={savingLayer}
          errors={layerCreationError}
          onSubmit={onCreateLayer}
        />
      ) : null}
    </div>
  );
}

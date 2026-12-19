import type { ReactNode } from "react";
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
import { SpecificationEditor } from "@/modules/shared/presentation/components/ui";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type {
  ArchitectureCatalogDto,
  ComponentTypeDto,
  LayerDto,
  ModuleDto,
} from "../../../application/model/dtos/architecture-design";
import { layerStatistics } from "../../../application/services/architecture-statistics";
import type { LayerTab } from "../../hooks/useLayerDetailLogic";
import type { UpdateLayerRequest } from "../../../application/model/vms/creation";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";
import {
  architectureHref,
  componentTypeHref,
  titleCase,
} from "../../utils/format";
import { CreateComponentTypeDialog } from "../organisms/CreateComponentTypeDialog";
import { EditLayerDialog } from "../organisms/EditLayerDialog";
import type { CreateComponentTypeFormInput } from "../../../application/model/vms/creation";

export interface LayerDetailTemplateProps {
  moduleId: string;
  layerId: string;
  module: ModuleDto | null;
  layer: LayerDto | null;
  architecture: ArchitectureCatalogDto | null;
  architectureScoped: boolean;
  bottomLayers: LayerDto[];
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationError: ApplicationError[] | null;
  savingSpecification: boolean;
  specificationSaveError: ApplicationError[] | null;
  saveSpecification: (input: UpdateSpecificationRequest) => Promise<boolean>;
  creatingComponentType: boolean;
  setCreatingComponentType: (creating: boolean) => void;
  savingComponentType: boolean;
  componentTypeCreationError: ApplicationError[] | null;
  onCreateComponentType: (
    input: CreateComponentTypeFormInput,
  ) => Promise<boolean>;
  editingLayer: boolean;
  setEditingLayer: (editing: boolean) => void;
  savingLayer: boolean;
  layerSaveError: ApplicationError[] | null;
  onSaveLayer: (input: UpdateLayerRequest) => Promise<boolean>;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
  onRetrySpecification: () => void;
  tab: LayerTab;
  onTabChange: (tab: LayerTab) => void;
}

export function LayerDetailTemplate({
  moduleId,
  layerId,
  module,
  layer,
  architecture,
  architectureScoped,
  bottomLayers,
  specification,
  specificationLoading,
  specificationError,
  savingSpecification,
  specificationSaveError,
  saveSpecification,
  creatingComponentType,
  setCreatingComponentType,
  savingComponentType,
  componentTypeCreationError,
  onCreateComponentType,
  editingLayer,
  setEditingLayer,
  savingLayer,
  layerSaveError,
  onSaveLayer,
  loading,
  modelLoaded,
  errors,
  onRetry,
  onRetrySpecification,
  tab,
  onTabChange,
}: LayerDetailTemplateProps) {

  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the layer" />;
  }

  if (modelLoaded && (!module || !layer)) {
    return (
      <EmptyState
        title="Layer not found"
        description={
          architectureScoped
            ? `No layer with the id “${layerId}” exists in this architecture.`
            : `No layer with the id “${layerId}” exists in this module.`
        }
        action={
          <Link
            to={
              architectureScoped && architecture
                ? architectureHref(architecture.id)
                : "/system"
            }
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            {architectureScoped ? "Back to architecture" : "Back to Modules"}
          </Link>
        }
      />
    );
  }

  if (!module || !layer) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
        action={<Button onClick={onRetry}>Try again</Button>}
      />
    );
  }

  const stats = layerStatistics(layer);
  const kindLabel = titleCase(layer.kind) || "Regular";
  const dependencies = [
    ...layer.dependencies,
    ...bottomLayers
      .filter(
        (candidate) =>
          !layer.dependencies.some((dependency) => dependency.id === candidate.id),
      )
      .map((candidate) => ({
        id: candidate.id,
        name: candidate.name,
        kind: "bottom",
      })),
  ];

  return (
    <div className="space-y-4">
      <PageHeader
        title={layer.name}
        description={`${kindLabel} layer · ${
          layer.dependencies.length > 0
            ? `depends on ${layer.dependencies
                .map((dependency) => dependency.name)
                .join(" and ")}.`
            : "no explicit dependencies."
        }`}
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to={ROUTES.ARCHITECTURE} className="hover:text-ink">
              Architecture
            </Link>
            <span>/</span>
            <Link
              to={
                architectureScoped
                  ? architectureHref(moduleId)
                  : `/system/${encodeURIComponent(module.id)}`
              }
              className="hover:text-ink"
            >
              {architectureScoped ? architecture?.name ?? module.name : module.name}
            </Link>
            <span>/</span>
            <span className="text-ink">{layer.name}</span>
          </>
        }
        actions={
          <>
            <Badge color="success" variant="soft">
              {kindLabel}
            </Badge>
            <Button
              variant="ghost"
              size="sm"
              onClick={() => setEditingLayer(true)}
            >
              Update
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the layer"
          onRetry={onRetry}
        />
      ) : null}

      <div className="grid items-start gap-3 lg:grid-cols-[1.55fr_1fr]">
        <section>
          <div
            role="tablist"
            aria-label="Layer sections"
            className="flex gap-4 border-b border-line px-1 text-[10px]"
          >
            {(
              [
                { id: "general", label: "General" },
                { id: "specification", label: "Specification" },
                {
                  id: "types",
                  label: `Component types ${stats.componentTypes}`,
                },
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
                module={module}
                layer={layer}
                architecture={architecture}
                architectureScoped={architectureScoped}
                dependencies={dependencies}
                kindLabel={kindLabel}
              />
            ) : null}

            {tab === "specification" ? (
              <SpecificationEditor
                document={specification}
                loading={specificationLoading}
                errors={specificationError}
                onRetry={onRetrySpecification}
                saving={savingSpecification}
                saveError={specificationSaveError}
                onSave={saveSpecification}
              />
            ) : null}

            {tab === "types" ? (
              <ComponentTypeList
                moduleId={module.id}
                layerId={layer.id}
                componentTypes={layer.componentTypes}
              />
            ) : null}
          </div>
        </section>

        <SectionCard
          title="Component types"
          actions={
            <>
              <Badge color="ghost" variant="outline">
                {stats.componentTypes}
              </Badge>
              <Button
                size="xs"
                variant="ghost"
                icon={undefined}
                onClick={() => setCreatingComponentType(true)}
              >
                + New
              </Button>
            </>
          }
        >
          {layer.componentTypes.length === 0 ? (
            <p className="py-3 text-center text-[10.5px] text-dim">
              No component types in this layer.
            </p>
          ) : (
            <div className="space-y-1">
              {layer.componentTypes.slice(0, 4).map((componentType) => (
                <ComponentTypeRow
                  key={componentType.id}
                  moduleId={module.id}
                  layerId={layer.id}
                  componentType={componentType}
                />
              ))}
              {layer.componentTypes.length > 4 ? (
                <button
                  type="button"
                  className="w-full rounded-lg px-2 py-1.5 text-left text-[9px] text-dim transition hover:bg-soft hover:text-muted"
                  onClick={() => onTabChange("types")}
                >
                  +{layer.componentTypes.length - 4} more — open the layer to see
                  all
                </button>
              ) : null}
            </div>
          )}
        </SectionCard>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          {moduleId}/{layer.id}
        </span>
        <span>
          {architectureScoped
            ? "Layers belong to the architecture"
            : "Layers follow the module contract"}
        </span>
      </div>

      {creatingComponentType ? (
        <CreateComponentTypeDialog
          onClose={() => setCreatingComponentType(false)}
          saving={savingComponentType}
          errors={componentTypeCreationError}
          onSubmit={onCreateComponentType}
        />
      ) : null}

      {editingLayer ? (
        <EditLayerDialog
          layer={layer}
          siblings={module.layers}
          onClose={() => setEditingLayer(false)}
          saving={savingLayer}
          errors={layerSaveError}
          onSubmit={onSaveLayer}
        />
      ) : null}
    </div>
  );
}

function GeneralTab({
  module,
  layer,
  architecture,
  architectureScoped,
  dependencies,
  kindLabel,
}: {
  module: ModuleDto;
  layer: LayerDto;
  architecture: ArchitectureCatalogDto | null;
  architectureScoped: boolean;
  dependencies: Array<{ id: string; name: string; kind?: string | null }>;
  kindLabel: string;
}) {
  return (
    <>
      <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
        <Field label={architectureScoped ? "Architecture" : "Module"}>
          <Link
            to={
              architectureScoped
                ? architectureHref(architecture?.id ?? module.id)
                : `/system/${encodeURIComponent(module.id)}`
            }
            className="text-brand hover:text-ink"
          >
            {architectureScoped ? architecture?.name ?? module.name : module.name}
          </Link>
        </Field>
        <Field label="Layer ID">
          <code className="font-mono text-[10.5px] text-ink/80">{layer.id}</code>
        </Field>
        <Field label="Name">
          <strong className="font-semibold">{layer.name}</strong>
        </Field>
        <Field label="Kind">
          <strong className="font-semibold">{kindLabel}</strong>
        </Field>
      </dl>

      <div className="mt-4">
        <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Effective dependencies
        </p>
        <div className="flex flex-wrap gap-1.5">
          {dependencies.length === 0 ? (
            <span className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9px] text-muted">
              None
            </span>
          ) : (
            dependencies.map((dependency) => (
              <span
                key={`${dependency.id}-${dependency.kind ?? "regular"}`}
                className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9px] text-muted"
              >
                {dependency.name}
                {dependency.kind?.toLowerCase() === "bottom" ? " · bottom" : ""}
              </span>
            ))
          )}
        </div>
      </div>

      <p className="mt-4 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
        {layerExplanation(layer.kind)}
      </p>
    </>
  );
}

function ComponentTypeList({
  moduleId,
  layerId,
  componentTypes,
}: {
  moduleId: string;
  layerId: string;
  componentTypes: ComponentTypeDto[];
}) {
  if (componentTypes.length === 0) {
    return (
      <EmptyState
        title="No component types"
        description="This layer does not define any component types yet."
        className="py-8"
      />
    );
  }

  return (
    <div className="space-y-1">
      {componentTypes.map((componentType) => (
        <ComponentTypeRow
          key={componentType.id}
          moduleId={moduleId}
          layerId={layerId}
          componentType={componentType}
          full
        />
      ))}
    </div>
  );
}

function ComponentTypeRow({
  moduleId,
  layerId,
  componentType,
  full = false,
}: {
  moduleId: string;
  layerId: string;
  componentType: ComponentTypeDto;
  full?: boolean;
}) {
  const abstract = componentType.kind.toLowerCase() === "abstract";

  return (
    <Link
      to={componentTypeHref(moduleId, layerId, componentType.id)}
      className="flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 transition hover:bg-soft-2"
    >
      <span
        aria-hidden="true"
        className={cn(
          "size-1.5 shrink-0 rounded-full",
          abstract ? "bg-violet" : "bg-brand",
        )}
      />
      <span className="min-w-0 flex-1">
        <strong className="block truncate text-[11px] font-semibold">
          {componentType.name}
        </strong>
        <small className="mt-0.5 block text-[9px] text-dim">
          {titleCase(componentType.kind)} · {componentType.components.length}{" "}
          components
        </small>
      </span>
      {componentType.isIncomplete ? (
        <Badge color="warning" variant="outline" size="xs">
          Incomplete
        </Badge>
      ) : null}
      {full ? (
        <ChevronRight aria-hidden="true" className="size-3.5 text-dim" />
      ) : (
        <ChevronRight aria-hidden="true" className="size-3 text-dim" />
      )}
    </Link>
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

function layerExplanation(kind?: string | null): string {
  switch (kind?.toLowerCase()) {
    case "bottom":
      return "The bottom layer. Every other layer may depend on it implicitly.";
    case "top":
      return "The top layer. It composes the inner layers and is not depended on by them.";
    default:
      return "An ordinary layer. It implicitly depends on the bottom layer and may declare explicit regular dependencies.";
  }
}

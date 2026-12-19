import type { ReactNode } from "react";
import {
  ChevronRight,
  FileCode2,
  Pencil,
  TextSearch,
} from "lucide-react";
import { Link } from "react-router-dom";
import type {
  FieldErrors,
  UseFormRegister,
} from "react-hook-form";

import type {
  BoundaryBindingDto,
  ComponentTypeDetailsDto,
  DeclaredPlaceholderDto,
  ModuleDto,
} from "@/modules/software-architecture";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { SpecificationEditor } from "@/modules/shared/presentation/components/ui";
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
import { cn } from "@/modules/shared/presentation/utils/cn";
import type { ComponentDetailsDto } from "../../../application/model/dtos/development";
import type { UpdateComponentRequest } from "../../../application/model/vms/component";
import type {
  ComponentTab,
  PlaceholderState,
} from "../../hooks/useComponentDetailLogic";
import { PlaceholderValueCard } from "../organisms/PlaceholderValueCard";
import { shortSha } from "../../utils/format";

export interface ComponentDetailTemplateProps {
  moduleId: string;
  componentId: string;
  module: ModuleDto | null;
  layerId: string;
  layerName: string;
  componentTypeId: string;
  componentTypeName: string;
  componentName: string;
  boundaryId: string;
  boundaryName: string;
  componentTypeDetails: ComponentTypeDetailsDto | null;
  componentTypeLoading: boolean;
  componentTypeError: ApplicationError[] | null;
  details: ComponentDetailsDto | null;
  detailsLoading: boolean;
  detailsError: ApplicationError[] | null;
  saveError: ApplicationError[] | null;
  boundaries: BoundaryBindingDto[];
  capabilities: Array<{
    id: string;
    name: string;
    slotId: string;
    capabilityTypeId: string;
    capabilityTypeName: string;
  }>;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationError: ApplicationError[] | null;
  specificationSaveError: ApplicationError[] | null;
  savingSpecification: boolean;
  saveSpecification: (input: UpdateSpecificationRequest) => Promise<boolean>;
  generalForm: {
    register: UseFormRegister<UpdateComponentRequest>;
    errors: FieldErrors<UpdateComponentRequest>;
  };
  onGeneralSubmit: () => void;
  savingGeneral: boolean;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  effectivePlaceholders: DeclaredPlaceholderDto[];
  placeholderStates: Record<string, PlaceholderState>;
  savePlaceholder: (placeholderId: string, content: string) => Promise<boolean>;
  reloadPlaceholder: (placeholderId: string) => void;
  savingPlaceholderId: string | null;
  tab: ComponentTab;
  onTabChange: (tab: ComponentTab) => void;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function ComponentDetailTemplate({
  moduleId,
  componentId,
  module,
  layerId,
  layerName,
  componentTypeId,
  componentTypeName,
  componentName,
  boundaryId,
  boundaryName,
  componentTypeDetails,
  componentTypeLoading,
  componentTypeError,
  details,
  detailsLoading,
  detailsError,
  saveError,
  boundaries,
  capabilities,
  specification,
  specificationLoading,
  specificationError,
  specificationSaveError,
  savingSpecification,
  saveSpecification,
  generalForm,
  onGeneralSubmit,
  savingGeneral,
  editing,
  setEditing,
  effectivePlaceholders,
  placeholderStates,
  savePlaceholder,
  reloadPlaceholder,
  savingPlaceholderId,
  tab,
  onTabChange,
  loading,
  modelLoaded,
  errors,
}: ComponentDetailTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the component" />;
  }

  if (modelLoaded && (!module || !componentTypeId || !componentId)) {
    return (
      <EmptyState
        title="Component not found"
        description={`No component with the id "${componentId}" exists in this module.`}
        action={
          <Link
            to="/development"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to Development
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
      />
    );
  }

  if (!detailsLoading && details === null) {
    return (
      <EmptyState
        title="Component not found"
        description={`The host has no component "${componentId}" in ${moduleId}/${layerId}/${componentTypeId}.`}
        action={
          <Link
            to="/development"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to Development
          </Link>
        }
      />
    );
  }

  const title = details?.name ?? (componentName || componentId);
  const typeName = details?.componentTypeName || componentTypeName;
  const boundary = details?.boundaryName || boundaryName;
  const sourceTracked = Boolean(details?.sourcePath);
  const componentTypeHref = `/system/${encodeURIComponent(
    moduleId,
  )}/layers/${encodeURIComponent(layerId)}/types/${encodeURIComponent(
    componentTypeId,
  )}`;

  return (
    <div className="space-y-4">
      <PageHeader
        title={title}
        description={`${typeName} component in the ${boundary} boundary.`}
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
            <Link
              to={`/system/${encodeURIComponent(moduleId)}`}
              className="hover:text-ink"
            >
              {module.name}
            </Link>
            <span>/</span>
            <span className="text-ink">{title}</span>
          </>
        }
        actions={
          <>
            <Badge
              color={sourceTracked ? "success" : "ghost"}
              variant="soft"
              size="sm"
            >
              {sourceTracked ? "Source tracked" : "No source"}
            </Badge>
            {!editing ? (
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
        <ErrorAlert
          errors={errors}
          title="Could not load the architecture model"
        />
      ) : null}
      {detailsError ? (
        <ErrorAlert
          errors={detailsError}
          title="Could not read the component"
        />
      ) : null}
      {saveError ? (
        <ErrorAlert errors={saveError} title="The change was not saved" />
      ) : null}
      {componentTypeError ? (
        <ErrorAlert
          errors={componentTypeError}
          title="Could not read the placeholder declarations"
        />
      ) : null}

      <div className="grid items-start gap-3 lg:grid-cols-[1.55fr_1fr]">
        <section>
          <div
            role="tablist"
            aria-label="Component sections"
            className="flex gap-4 overflow-x-auto overflow-y-hidden border-b border-line px-1 text-[10px]"
          >
            {(
              [
                { id: "general", label: "General" },
                { id: "specification", label: "Specification" },
                { id: "source", label: "Source file" },
                {
                  id: "placeholders",
                  label: `Placeholders ${effectivePlaceholders.length}`,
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
                  "-mb-px whitespace-nowrap border-b-2 px-1 py-2.5 font-semibold transition",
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
                moduleId={moduleId}
                layerId={layerId}
                layerName={layerName}
                componentTypeName={typeName}
                boundaryTargetId={details?.boundaryTargetId ?? boundaryId}
                boundaryName={boundary}
                componentId={componentId}
                details={details}
                detailsLoading={detailsLoading}
                boundaries={boundaries}
                editing={editing}
                setEditing={setEditing}
                generalForm={generalForm}
                onGeneralSubmit={onGeneralSubmit}
                savingGeneral={savingGeneral}
                componentTypeHref={componentTypeHref}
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

            {tab === "source" ? <SourceTab details={details} /> : null}

            {tab === "placeholders" ? (
              <PlaceholdersTab
                loading={componentTypeLoading}
                componentType={componentTypeDetails}
                componentTypeHref={componentTypeHref}
                placeholders={effectivePlaceholders}
                states={placeholderStates}
                savingPlaceholderId={savingPlaceholderId}
                onSave={savePlaceholder}
                onReload={reloadPlaceholder}
              />
            ) : null}
          </div>
        </section>

        <div className="grid gap-3">
          <SectionCard title="Source status">
            {detailsLoading && !details ? (
              <LoadingPanel label="Reading the source" className="min-h-16" />
            ) : details?.sourcePath ? (
              <>
                <code className="block break-all rounded-lg bg-soft px-2.5 py-2 font-mono text-[9.5px] text-ink/80">
                  {details.sourcePath}
                </code>
                <div className="mt-2 flex items-center justify-between gap-2 text-[9.5px] text-dim">
                  <span className="font-mono" title={details.sourceSha256 ?? ""}>
                    sha-256 {shortSha(details.sourceSha256)}
                  </span>
                  <Badge color="success" size="xs">
                    Tracked
                  </Badge>
                </div>
                <p className="mt-2 text-[9px] leading-relaxed text-dim">
                  Drift verification uses the workspace scan; the read-only
                  source view arrives with the workspace pages.
                </p>
              </>
            ) : (
              <p className="py-2 text-center text-[10.5px] text-dim">
                No source file is tracked for this component.
              </p>
            )}
          </SectionCard>

          <SectionCard
            title="Capabilities"
            actions={
              <Badge color="ghost" variant="outline">
                {capabilities.length}
              </Badge>
            }
          >
            {capabilities.length === 0 ? (
              <p className="py-2 text-center text-[10.5px] text-dim">
                No capability references this component yet.
              </p>
            ) : (
              <div className="space-y-1">
                {capabilities.map((capability) => (
                  <Link
                    key={capability.id}
                    to={`/architecture/${encodeURIComponent(
                      module?.architectureId ?? moduleId,
                    )}/capability-types/${encodeURIComponent(
                      capability.capabilityTypeId,
                    )}`}
                    className="flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2 transition hover:bg-soft-2"
                  >
                    <span
                      aria-hidden="true"
                      className="size-1.5 shrink-0 rounded-full bg-brand"
                    />
                    <span className="min-w-0 flex-1">
                      <strong className="block truncate text-[10.5px] font-semibold">
                        {capability.name}
                      </strong>
                      <small className="mt-0.5 block truncate text-[9px] text-dim">
                        slot {capability.slotId} · {capability.capabilityTypeName}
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
          </SectionCard>

        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          {moduleId}/{layerId}/{componentTypeId}
        </span>
        <span>Specifications are editable; source is read-only</span>
      </div>
    </div>
  );
}

function GeneralTab({
  moduleId,
  layerId,
  layerName,
  componentTypeName,
  boundaryTargetId,
  boundaryName,
  componentId,
  details,
  detailsLoading,
  boundaries,
  editing,
  setEditing,
  generalForm,
  onGeneralSubmit,
  savingGeneral,
  componentTypeHref,
}: {
  moduleId: string;
  layerId: string;
  layerName: string;
  componentTypeName: string;
  boundaryTargetId: string;
  boundaryName: string;
  componentId: string;
  details: ComponentDetailsDto | null;
  detailsLoading: boolean;
  boundaries: BoundaryBindingDto[];
  editing: boolean;
  setEditing: (editing: boolean) => void;
  generalForm: ComponentDetailTemplateProps["generalForm"];
  onGeneralSubmit: () => void;
  savingGeneral: boolean;
  componentTypeHref: string;
}) {
  if (detailsLoading && !details) {
    return <LoadingPanel label="Reading the component" className="min-h-24" />;
  }

  if (editing && details) {
    return (
      <form onSubmit={(event) => void event.preventDefault()}>
        <div className="grid gap-3 sm:grid-cols-2">
          <div>
            <label
              htmlFor="component-name"
              className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Name
            </label>
            <input
              id="component-name"
              type="text"
              {...generalForm.register("name")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
            />
            {generalForm.errors.name ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {generalForm.errors.name.message}
              </p>
            ) : null}
          </div>
          <div>
            <label
              htmlFor="component-boundary"
              className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Boundary
            </label>
            <select
              id="component-boundary"
              {...generalForm.register("boundaryBindingId")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
            >
              {boundaries.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name} ({item.targetBoundaryId})
                </option>
              ))}
            </select>
            {generalForm.errors.boundaryBindingId ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {generalForm.errors.boundaryBindingId.message}
              </p>
            ) : null}
          </div>
        </div>

        <p className="mt-3 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
          The component type and layer are structural; this update changes the
          name and boundary only. Template rendering uses the new values on the
          next workspace scan.
        </p>

        <div className="mt-4 flex gap-2">
          <Button
            size="sm"
            loading={savingGeneral}
            onClick={() => void onGeneralSubmit()}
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
        <Field label="Module">
          <Link
            to={`/system/${encodeURIComponent(moduleId)}`}
            className="text-brand hover:text-ink"
          >
            {moduleId}
          </Link>
        </Field>
        <Field label="Layer">
          <Link
            to={`/system/${encodeURIComponent(moduleId)}/layers/${encodeURIComponent(layerId)}`}
            className="text-brand hover:text-ink"
          >
            {layerName}
          </Link>
        </Field>
        <Field label="Component type">
          <Link to={componentTypeHref} className="text-brand hover:text-ink">
            {componentTypeName}
          </Link>
        </Field>
        <Field label="Boundary">
          <Link
            to={`/system/boundaries/${encodeURIComponent(boundaryTargetId)}`}
            className="text-brand hover:text-ink"
          >
            {boundaryName}
          </Link>
        </Field>
        <Field label="Component ID">
          <code className="font-mono text-[10.5px] text-ink/80">
            {componentId}
          </code>
        </Field>
        <Field label="Name">
          <strong className="font-semibold">{details?.name ?? componentId}</strong>
        </Field>
      </dl>

      <div className="mt-4">
        <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Source file
        </p>
        {details?.sourcePath ? (
          <code className="block break-all rounded-lg bg-soft px-2.5 py-2 font-mono text-[10px] text-ink/80">
            {details.sourcePath}
          </code>
        ) : (
          <p className="text-[10px] text-dim">No source file is tracked.</p>
        )}
      </div>

      <div className="mt-4">
        <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Placeholder values
        </p>
        {details && details.placeholderValues.length > 0 ? (
          <div className="flex flex-wrap gap-1.5">
            {details.placeholderValues.map((value) => (
              <span
                key={value.id}
                className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 font-mono text-[9px] text-muted"
                title={value.sha256}
              >
                {value.id} · {shortSha(value.sha256)}
              </span>
            ))}
          </div>
        ) : (
          <p className="text-[10px] text-dim">
            No placeholder values are stored yet. Open the Placeholders tab to
            start.
          </p>
        )}
      </div>
    </>
  );
}

function SourceTab({ details }: { details: ComponentDetailsDto | null }) {
  if (!details?.sourcePath) {
    return (
      <EmptyState
        icon={<FileCode2 aria-hidden="true" className="size-5" />}
        title="No source file"
        description="This component is not bound to a source file in the model."
        className="py-8"
      />
    );
  }

  return (
    <div>
      <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
        Tracked source file
      </p>
      <code className="mt-1 block break-all rounded-lg bg-soft px-2.5 py-2 font-mono text-[10px] text-ink/80">
        {details.sourcePath}
      </code>
      <p className="mt-3 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
        Model hash
      </p>
      <code
        className="mt-1 block break-all font-mono text-[9.5px] text-muted"
        title={details.sourceSha256 ?? ""}
      >
        {details.sourceSha256 ?? "no hash"}
      </code>
      <p className="mt-3 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
        Source is read-only. The workspace source view (file content, drift and
        ignore rules) arrives with the workspace stage; this page shows the
        tracked path and hash only.
      </p>
    </div>
  );
}

function PlaceholdersTab({
  loading,
  componentType,
  componentTypeHref,
  placeholders,
  states,
  savingPlaceholderId,
  onSave,
  onReload,
}: {
  loading: boolean;
  componentType: ComponentTypeDetailsDto | null;
  componentTypeHref: string;
  placeholders: DeclaredPlaceholderDto[];
  states: Record<string, PlaceholderState>;
  savingPlaceholderId: string | null;
  onSave: (placeholderId: string, content: string) => Promise<boolean>;
  onReload: (placeholderId: string) => void;
}) {
  if (loading && !componentType) {
    return (
      <LoadingPanel
        label="Reading the placeholder declarations"
        className="min-h-32"
      />
    );
  }

  if (placeholders.length === 0) {
    return (
      <EmptyState
        icon={<TextSearch aria-hidden="true" className="size-5" />}
        title="No placeholders"
        description="The component type declares no placeholders and inherits none from a base type, so there is nothing to fill."
        className="py-8"
        action={
          <Link
            to={componentTypeHref}
            className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[11px] font-semibold text-ink transition hover:border-brand/40"
          >
            Open component type
          </Link>
        }
      />
    );
  }

  return (
    <div className="space-y-2.5">
      <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
        Effective placeholders ({placeholders.length})
      </p>

      {placeholders.map((placeholder) => {
        const state = states[placeholder.id] ?? {
          value: null,
          loading: false,
          error: null,
          saveError: null,
        };

        return (
          <PlaceholderValueCard
            key={placeholder.id}
            placeholder={placeholder}
            value={state.value}
            loading={state.loading}
            errors={state.error}
            saveErrors={state.saveError}
            saving={savingPlaceholderId === placeholder.id}
            onSave={(content) => onSave(placeholder.id, content)}
            onReload={() => onReload(placeholder.id)}
          />
        );
      })}

      <p className="rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
        Values are stored beside the model specifications. Writes use SHA-256
        concurrency: a value that changed in the meantime is rejected with 409
        instead of being overwritten.
      </p>
    </div>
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

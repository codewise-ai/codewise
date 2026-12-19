import type { ReactNode } from "react";
import {
  Check,
  ChevronRight,
  FileCode2,
  Pencil,
  Plus,
  Trash2,
} from "lucide-react";
import { Link } from "react-router-dom";
import { useFieldArray, useWatch, type Control } from "react-hook-form";
import type {
  FieldErrors,
  UseFormHandleSubmit,
  UseFormRegister,
} from "react-hook-form";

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
import type {
  ArchitectureCatalogDto,
  ComponentTypeDetailsDto,
  ComponentTypeDto,
  DeclaredFieldDto,
  LayerDto,
  ModuleDto,
  TemplateAssetDto,
} from "../../../application/model/dtos/architecture-design";
import type { PagingOptions } from "@/common/model/types/paging";
import { COMPONENT_TYPE_KINDS } from "../../../application/constants/ComponentTypeKinds";
import { PLACEHOLDER_VALUE_TYPES } from "../../../application/constants/PLACEHOLDER_VALUE_TYPES";
import { COMPONENT_CARDINALITIES } from "../../../application/model/vms/component-type";
import type {
  UpdateComponentTypePlaceholdersRequest,
} from "../../../application/model/vms/component-type";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import type { ComponentTypeTab } from "../../hooks/useComponentTypeDetailLogic";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { architectureHref, layerHref, titleCase } from "../../utils/format";

function cardinalityLabel(cardinality: string): string {
  switch (cardinality) {
    case "one-per-boundary":
      return "One per boundary";
    case "one-per-layer":
      return "One per layer";
    case "one-per-module":
      return "One per module";
    default:
      return "Many";
  }
}
import type {
  UpdateComponentTypeContentTemplateRequest,
  UpdateComponentTypeGeneralRequest,
  UpdateComponentTypePathTemplateRequest,
  UpdateComponentTypeSampleRequest,
} from "../../../application/model/vms/component-type";

export interface ComponentTypeTemplateProps {
  moduleId: string;
  layerId: string;
  componentTypeId: string;
  module: ModuleDto | null;
  layer: LayerDto | null;
  architecture: ArchitectureCatalogDto | null;
  architectureScoped: boolean;
  componentType: ComponentTypeDto | null;
  details: ComponentTypeDetailsDto | null;
  detailsLoading: boolean;
  detailsError: ApplicationError[] | null;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationError: ApplicationError[] | null;
  savingSpecification: boolean;
  specificationSaveError: ApplicationError[] | null;
  saveSpecification: (
    input: UpdateSpecificationRequest,
  ) => Promise<boolean>;
  pathTemplate: TemplateAssetDto | null;
  contentTemplate: TemplateAssetDto | null;
  sample: TemplateAssetDto | null;
  templatesLoading: boolean;
  templateError: ApplicationError[] | null;
  sampleLoading: boolean;
  sampleError: ApplicationError[] | null;
  sampleSaveError: ApplicationError[] | null;
  savingGeneral: boolean;
  savingPathTemplate: boolean;
  savingContentTemplate: boolean;
  savingSample: boolean;
  savingPlaceholders: boolean;
  saveError: ApplicationError[] | null;
  completion: Array<{ id: string; label: string; ok: boolean }>;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  editingPlaceholders: boolean;
  setEditingPlaceholders: (editing: boolean) => void;
  placeholdersForm: {
    register: UseFormRegister<UpdateComponentTypePlaceholdersRequest>;
    control: Control<UpdateComponentTypePlaceholdersRequest>;
    errors: FieldErrors<UpdateComponentTypePlaceholdersRequest>;
  };
  onPlaceholdersSubmit: () => void;
  componentsList: {
    searchTerm: string;
    pagingOptions: PagingOptions;
    items: ComponentTypeDto["components"];
    totalItemsCount: number;
    onSearchSubmit: (value: string) => void;
    onClear: () => void;
    onPageChange: (page: number) => void;
    onPageSizeChange: (size: number) => void;
  };
  generalForm: {
    register: UseFormRegister<UpdateComponentTypeGeneralRequest>;
    handleSubmit: UseFormHandleSubmit<UpdateComponentTypeGeneralRequest>;
    errors: FieldErrors<UpdateComponentTypeGeneralRequest>;
  };
  pathTemplateForm: {
    register: UseFormRegister<UpdateComponentTypePathTemplateRequest>;
    handleSubmit: UseFormHandleSubmit<UpdateComponentTypePathTemplateRequest>;
    errors: FieldErrors<UpdateComponentTypePathTemplateRequest>;
  };
  contentTemplateForm: {
    register: UseFormRegister<UpdateComponentTypeContentTemplateRequest>;
    handleSubmit: UseFormHandleSubmit<UpdateComponentTypeContentTemplateRequest>;
    errors: FieldErrors<UpdateComponentTypeContentTemplateRequest>;
  };
  sampleForm: {
    register: UseFormRegister<UpdateComponentTypeSampleRequest>;
    handleSubmit: UseFormHandleSubmit<UpdateComponentTypeSampleRequest>;
    errors: FieldErrors<UpdateComponentTypeSampleRequest>;
  };
  onGeneralSubmit: () => void;
  onPathTemplateSubmit: () => void;
  onContentTemplateSubmit: () => void;
  onSampleSubmit: () => void;
  tab: ComponentTypeTab;
  onTabChange: (tab: ComponentTypeTab) => void;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function ComponentTypeTemplate({
  moduleId,
  layerId,
  componentTypeId,
  module,
  layer,
  architecture,
  architectureScoped,
  componentType,
  details,
  detailsLoading,
  detailsError,
  specification,
  specificationLoading,
  specificationError,
  savingSpecification,
  specificationSaveError,
  saveSpecification,
  pathTemplate,
  contentTemplate,
  sample,
  templatesLoading,
  templateError,
  sampleLoading,
  sampleError,
  sampleSaveError,
  savingGeneral,
  savingPathTemplate,
  savingContentTemplate,
  savingSample,
  savingPlaceholders,
  saveError,
  completion,
  editing,
  setEditing,
  editingPlaceholders,
  setEditingPlaceholders,
  placeholdersForm,
  onPlaceholdersSubmit,
  componentsList,
  generalForm,
  pathTemplateForm,
  contentTemplateForm,
  sampleForm,
  onGeneralSubmit,
  onPathTemplateSubmit,
  onContentTemplateSubmit,
  onSampleSubmit,
  tab,
  onTabChange,
  loading,
  modelLoaded,
  errors,
}: ComponentTypeTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the component type" />;
  }

  if (modelLoaded && (!module || !layer || !componentType)) {
    return (
      <EmptyState
        title="Component type not found"
        description={`No component type with the id “${componentTypeId}” exists in this layer.`}
        action={
          <Link
            to={layerHref(moduleId, layerId)}
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to layer
          </Link>
        }
      />
    );
  }

  if (!module || !layer || !componentType) {
    return (
      <EmptyState
        title="No architecture model"
        description="Start the Codewise host and retry."
      />
    );
  }

  const kind = titleCase(componentType.kind) || "Concrete";
  const abstract = componentType.kind.toLowerCase() === "abstract";
  const inheritedNote =
    details?.contentTemplateInheritedFrom ??
    details?.filePathTemplateInheritedFrom ??
    null;

  return (
    <div className="space-y-4">
      <PageHeader
        title={componentType.name}
        description={`${kind} component type · ${componentType.components.length} components.`}
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to="/architecture" className="hover:text-ink">
              Architecture
            </Link>
            <span>/</span>
            <Link
              to={
                architectureScoped
                  ? architectureHref(module.id)
                  : `/system/${encodeURIComponent(module.id)}`
              }
              className="hover:text-ink"
            >
              {architectureScoped ? architecture?.name ?? module.name : module.name}
            </Link>
            <span>/</span>
            <Link to={layerHref(moduleId, layerId)} className="hover:text-ink">
              {layer.name}
            </Link>
            <span>/</span>
            <span className="text-ink">{componentType.name}</span>
          </>
        }
        actions={
          <>
            <Badge color={abstract ? "secondary" : "success"} variant="soft">
              {kind}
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
      {saveError ? (
        <ErrorAlert errors={saveError} title="The change was not saved" />
      ) : null}
      {templateError ? (
        <ErrorAlert
          errors={templateError}
          title="Could not read the templates"
        />
      ) : null}
      {detailsError ? (
        <ErrorAlert
          errors={detailsError}
          title="Could not read the component type"
        />
      ) : null}

      <div className="grid items-start gap-3 lg:grid-cols-[1.55fr_1fr]">
        <section>
          <div
            role="tablist"
            aria-label="Component type sections"
            className="flex gap-4 overflow-x-auto overflow-y-hidden border-b border-line px-1 text-[10px]"
          >
            {(
              [
                { id: "general", label: "General" },
                { id: "specification", label: "Specification" },
                { id: "path-template", label: "Path template" },
                { id: "content-template", label: "Content template" },
                { id: "sample", label: "Sample" },
                {
                  id: "placeholders",
                  label: `Placeholders ${details?.effectivePlaceholders.length ?? componentType.placeholders.length}`,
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
                moduleOwnerId={module.id}
                layerId={layerId}
                architecture={architecture}
                architectureScoped={architectureScoped}
                details={details}
                editing={editing}
                setEditing={setEditing}
                generalForm={generalForm}
                onGeneralSubmit={onGeneralSubmit}
                savingGeneral={savingGeneral}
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

            {tab === "path-template" ? (
              <PathTemplateTab
                details={details}
                pathTemplate={pathTemplate}
                loading={templatesLoading}
                pathTemplateForm={pathTemplateForm}
                onPathTemplateSubmit={onPathTemplateSubmit}
                savingPathTemplate={savingPathTemplate}
              />
            ) : null}

            {tab === "content-template" ? (
              <ContentTemplateTab
                details={details}
                contentTemplate={contentTemplate}
                loading={templatesLoading}
                contentTemplateForm={contentTemplateForm}
                onContentTemplateSubmit={onContentTemplateSubmit}
                savingContentTemplate={savingContentTemplate}
              />
            ) : null}

            {tab === "sample" ? (
              <SampleTab
                details={details}
                sample={sample}
                loading={sampleLoading}
                error={sampleError}
                saveError={sampleSaveError}
                sampleForm={sampleForm}
                onSampleSubmit={onSampleSubmit}
                savingSample={savingSample}
              />
            ) : null}

            {tab === "placeholders" ? (
              <PlaceholdersTab
                details={details}
                loading={detailsLoading}
                editing={editingPlaceholders}
                setEditing={setEditingPlaceholders}
                placeholdersForm={placeholdersForm}
                onPlaceholdersSubmit={onPlaceholdersSubmit}
                savingPlaceholders={savingPlaceholders}
              />
            ) : null}
          </div>
        </section>

        <div className="grid gap-3">
          <SectionCard
            title="Components"
            actions={
              <>
                <Badge color="ghost" variant="outline">
                  {componentsList.totalItemsCount}
                </Badge>
                <span
                  className="cursor-not-allowed text-dim"
                  title="Components are created through MCP; the HTTP API cannot create them yet"
                >
                  + New
                </span>
              </>
            }
          >
            <SearchForm
              searchTerm={componentsList.searchTerm}
              onSubmit={componentsList.onSearchSubmit}
              placeholder="Search components…"
              showSubmitButton={false}
              showClearButton
              onClear={() => componentsList.onSearchSubmit("")}
              pageSize={componentsList.pagingOptions.pageSize}
              onPageSizeChange={componentsList.onPageSizeChange}
              showPageSize
              className="mb-2"
            />

            {componentsList.items.length === 0 ? (
              <p className="py-3 text-center text-[10.5px] text-dim">
                {componentsList.searchTerm
                  ? "No component matches the search."
                  : "No components of this type yet."}
              </p>
            ) : (
              <div className="space-y-1">
                {componentsList.items.map((component) => (
                  <Link
                    key={component.id}
                    to={`/development/${encodeURIComponent(module.id)}/${encodeURIComponent(layerId)}/${encodeURIComponent(componentTypeId)}/${encodeURIComponent(component.id)}`}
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
                      <small className="mt-0.5 block text-[9px] text-dim">
                        {component.boundary.name} boundary
                      </small>
                    </span>
                    <ChevronRight
                      aria-hidden="true"
                      className="size-3.5 text-dim"
                    />
                  </Link>
                ))}
              </div>
            )}

            <div className="mt-2">
              <Pagination
                currentPage={componentsList.pagingOptions.pageIndex ?? 1}
                pageSize={componentsList.pagingOptions.pageSize ?? 10}
                totalItemsCount={componentsList.totalItemsCount}
                onPageChange={componentsList.onPageChange}
                disabled={false}
              />
            </div>
          </SectionCard>

          <SectionCard title="Completion">
            {detailsLoading ? (
              <LoadingPanel label="Checking completion" className="min-h-16" />
            ) : details ? (
              <>
                <div className="mb-2 flex items-baseline justify-between">
                  <b className="text-[17px] text-ink">
                    {completion.filter((item) => item.ok).length} /{" "}
                    {completion.length}
                  </b>
                  <span className="text-[9px] text-dim">
                    requirements met
                  </span>
                </div>
                <div className="h-1.5 overflow-hidden rounded-full bg-soft">
                  <div
                    className="h-full rounded-full bg-brand transition-all"
                    style={{
                      width: `${
                        (completion.filter((item) => item.ok).length /
                          completion.length) *
                        100
                      }%`,
                    }}
                  />
                </div>
                <ul className="mt-3 space-y-1.5">
                  {completion.map((item) => (
                    <li
                      key={item.id}
                      className="flex items-center gap-2 text-[10.5px]"
                    >
                      <span
                        aria-hidden="true"
                        className={cn(
                          "grid size-4 shrink-0 place-items-center rounded-full",
                          item.ok
                            ? "bg-brand/15 text-brand"
                            : "bg-soft-2 text-dim",
                        )}
                      >
                        <Check aria-hidden="true" className="size-2.5" />
                      </span>
                      <span className={item.ok ? "text-muted" : "text-dim"}>
                        {item.label}
                      </span>
                    </li>
                  ))}
                </ul>
                {inheritedNote ? (
                  <p className="mt-3 text-[9.5px] leading-relaxed text-dim">
                    Some templates are inherited from “{inheritedNote}”.
                  </p>
                ) : null}
              </>
            ) : (
              <p className="py-2 text-center text-[10.5px] text-dim">
                Completion is unknown until the details load.
              </p>
            )}
          </SectionCard>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          {moduleId}/{layerId}/{componentType.id}
        </span>
        <span>Templates are Scriban</span>
      </div>
    </div>
  );
}

function GeneralTab({
  moduleId,
  moduleOwnerId,
  layerId,
  architecture,
  architectureScoped,
  details,
  editing,
  setEditing,
  generalForm,
  onGeneralSubmit,
  savingGeneral,
  detailsLoading,
}: {
  moduleId: string;
  moduleOwnerId: string;
  layerId: string;
  architecture: ArchitectureCatalogDto | null;
  architectureScoped: boolean;
  details: ComponentTypeDetailsDto | null;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  generalForm: ComponentTypeTemplateProps["generalForm"];
  onGeneralSubmit: () => void;
  savingGeneral: boolean;
  detailsLoading: boolean;
}) {
  if (detailsLoading || !details) {
    return (
      <LoadingPanel label="Reading the component type" className="min-h-24" />
    );
  }

  if (editing) {
    return (
      <form onSubmit={(event) => void event.preventDefault()}>
        <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
          <Field label="Component type ID">
            <code className="font-mono text-[10.5px] text-ink/80">
              {details.componentTypeId}
            </code>
          </Field>
          <div />
          <div>
            <label
              htmlFor="component-type-name"
              className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Name
            </label>
            <input
              id="component-type-name"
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
              htmlFor="component-type-kind"
              className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Kind
            </label>
            <select
              id="component-type-kind"
              {...generalForm.register("kind")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
            >
              {COMPONENT_TYPE_KINDS.map((kind) => (
                <option key={kind} value={kind}>
                  {titleCase(kind)}
                </option>
              ))}
            </select>
            {generalForm.errors.kind ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {generalForm.errors.kind.message}
              </p>
            ) : null}
          </div>
          <div>
            <label
              htmlFor="component-type-cardinality"
              className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Cardinality
            </label>
            <select
              id="component-type-cardinality"
              {...generalForm.register("cardinality")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
            >
              {COMPONENT_CARDINALITIES.map((cardinality) => (
                <option key={cardinality} value={cardinality}>
                  {cardinalityLabel(cardinality)}
                </option>
              ))}
            </select>
          </div>
          <div className="sm:col-span-2">
            <label className="flex items-start gap-2 rounded-lg bg-soft px-2.5 py-2">
              <input
                type="checkbox"
                {...generalForm.register("requiresTemplate")}
                className="mt-0.5 size-3 accent-[color:var(--cw-accent)]"
              />
              <span className="text-[10px] leading-relaxed text-muted">
                <strong className="block font-semibold text-ink">
                  Require content template
                </strong>
                When off, an agent may author the source file freely. When on,
                the written file must exactly match the rendered content
                template.
              </span>
            </label>
          </div>
        </dl>

        <p className="mt-3 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
          The declared placeholders and the base type travel unchanged with this
          update; the model replaces them on every PUT.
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
        <Field label={architectureScoped ? "Architecture" : "Module"}>
          <Link
            to={
              architectureScoped
                ? architectureHref(architecture?.id ?? moduleOwnerId)
                : `/system/${encodeURIComponent(moduleOwnerId)}`
            }
            className="text-brand hover:text-ink"
          >
            {architectureScoped ? architecture?.name ?? moduleOwnerId : moduleOwnerId}
          </Link>
        </Field>
        <Field label="Layer">
          <Link
            to={layerHref(moduleId, layerId)}
            className="text-brand hover:text-ink"
          >
            {layerId}
          </Link>
        </Field>
        <Field label="Name">
          <strong className="font-semibold">{details.name}</strong>
        </Field>
        <Field label="Kind">
          <strong className="font-semibold">{titleCase(details.kind)}</strong>
        </Field>
        <Field label="Cardinality">
          <strong className="font-semibold">
            {cardinalityLabel(details.cardinality || "many")}
          </strong>
        </Field>
        <Field label="Base type">
          {details.baseComponentTypeKey ? (
            <code className="font-mono text-[10px] text-ink/70">
              {details.baseComponentTypeKey}
            </code>
          ) : (
            <span className="text-dim">None</span>
          )}
        </Field>
        <Field label="Content template">
          {details.requiresTemplate ? (
            <Badge color="secondary" variant="soft">
              Required
            </Badge>
          ) : (
            <Badge color="ghost" variant="outline">
              Optional
            </Badge>
          )}
        </Field>
        <Field label="Components">
          <span>{details.componentCount}</span>
        </Field>
      </dl>

      <div className="mt-4">
        <p className="mb-1.5 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Effective path template
        </p>
        <code className="block break-all rounded-lg bg-soft px-2.5 py-2 font-mono text-[10px] text-ink/80">
          {details.effectiveFilePathTemplate ?? "Not set"}
        </code>
      </div>

      {details.isIncomplete ? (
        <p className="mt-3 rounded-lg border border-amber/30 bg-amber/10 px-3 py-2 text-[9.5px] text-amber">
          This type is incomplete: give it a kind and an effective path template
          {details.requiresTemplate ? ", plus a content template," : ""} to make
          it usable.
        </p>
      ) : null}
    </>
  );
}

function PathTemplateTab({
  details,
  pathTemplate,
  loading,
  pathTemplateForm,
  onPathTemplateSubmit,
  savingPathTemplate,
}: {
  details: ComponentTypeDetailsDto | null;
  pathTemplate: TemplateAssetDto | null;
  loading: boolean;
  pathTemplateForm: ComponentTypeTemplateProps["pathTemplateForm"];
  onPathTemplateSubmit: () => void;
  savingPathTemplate: boolean;
}) {
  if (loading || !details) {
    return <LoadingPanel label="Reading the path template" className="min-h-32" />;
  }

  const effective = pathTemplate?.content ?? details.effectiveFilePathTemplate;
  const inheritedFrom = details.filePathTemplateInheritedFrom;

  return (
    <form onSubmit={(event) => void event.preventDefault()}>
      <div className="flex flex-wrap items-center gap-2">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Path template
        </p>
        {inheritedFrom ? (
          <Badge color="accent" variant="outline" size="xs">
            inherited from {inheritedFrom}
          </Badge>
        ) : null}
      </div>
      {effective ? (
        <code className="mt-1 block break-all font-mono text-[10px] text-ink/70">
          {effective}
        </code>
      ) : null}

      <label
        htmlFor="component-type-path-template"
        className="mt-3 block text-[9.5px] text-dim"
      >
        Edit the local path template (Scriban)
      </label>
      <textarea
        id="component-type-path-template"
        rows={3}
        {...pathTemplateForm.register("content")}
        className="mt-1 w-full rounded-lg border border-line bg-panel-2 p-3 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
      />
      {pathTemplateForm.errors.content ? (
        <p className="mt-1 text-[9.5px] text-danger">
          {pathTemplateForm.errors.content.message}
        </p>
      ) : null}

      <p className="mt-2 text-[9.5px] leading-relaxed text-dim">
        Saving overwrites the local template with SHA-256 concurrency: if the
        effective template changed in the meantime, the host rejects the write.
      </p>

      <div className="mt-3">
        <Button
          size="sm"
          loading={savingPathTemplate}
          onClick={() => void onPathTemplateSubmit()}
        >
          Save path template
        </Button>
      </div>
    </form>
  );
}

function ContentTemplateTab({
  details,
  contentTemplate,
  loading,
  contentTemplateForm,
  onContentTemplateSubmit,
  savingContentTemplate,
}: {
  details: ComponentTypeDetailsDto | null;
  contentTemplate: TemplateAssetDto | null;
  loading: boolean;
  contentTemplateForm: ComponentTypeTemplateProps["contentTemplateForm"];
  onContentTemplateSubmit: () => void;
  savingContentTemplate: boolean;
}) {
  if (loading || !details) {
    return (
      <LoadingPanel label="Reading the content template" className="min-h-32" />
    );
  }

  if (!contentTemplate) {
    return (
      <form onSubmit={(event) => void event.preventDefault()}>
        <EmptyState
          icon={<FileCode2 aria-hidden="true" className="size-5" />}
          title="No content template"
          description={
            details.requiresTemplate
              ? "Neither this type nor its ancestors define a Scriban content template. Create one below; the host validates the rendering syntax."
              : "This type does not require a content template: agents may author the source file freely. You can still add one to preview or generate content."
          }
          className="py-6"
        />
        <label
          htmlFor="component-type-content-template"
          className="mt-3 block text-[9.5px] text-dim"
        >
          New content template (Scriban)
        </label>
        <textarea
          id="component-type-content-template"
          rows={10}
          {...contentTemplateForm.register("content")}
          className="mt-1 w-full rounded-lg border border-line bg-panel-2 p-3 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {contentTemplateForm.errors.content ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {contentTemplateForm.errors.content.message}
          </p>
        ) : null}
        <div className="mt-3">
          <Button
            size="sm"
            loading={savingContentTemplate}
            onClick={() => void onContentTemplateSubmit()}
          >
            Create content template
          </Button>
        </div>
      </form>
    );
  }

  const inheritedFrom = details.contentTemplateInheritedFrom;

  return (
    <form onSubmit={(event) => void event.preventDefault()}>
      <div className="flex flex-wrap items-center gap-2">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Content template
        </p>
        {inheritedFrom ? (
          <Badge color="accent" variant="outline" size="xs">
            inherited from {inheritedFrom}
          </Badge>
        ) : null}
        {inheritedFrom ? (
          <span className="text-[9px] text-dim">
            Saving creates a local override for this type.
          </span>
        ) : null}
        {!details.requiresTemplate ? (
          <Badge color="ghost" variant="outline" size="xs">
            optional
          </Badge>
        ) : null}
      </div>

      <label
        htmlFor="component-type-content-template"
        className="mt-1 block text-[9.5px] text-dim"
      >
        Edit the content template (Scriban)
      </label>
      <textarea
        id="component-type-content-template"
        rows={12}
        {...contentTemplateForm.register("content")}
        className="mt-1 w-full rounded-lg border border-line bg-panel-2 p-3 font-mono text-[10.5px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
      />
      {contentTemplateForm.errors.content ? (
        <p className="mt-1 text-[9.5px] text-danger">
          {contentTemplateForm.errors.content.message}
        </p>
      ) : null}

      <p className="mt-2 text-[9.5px] leading-relaxed text-dim">
        Saving uses SHA-256 concurrency: a stale write is rejected with 409 so
        concurrent edits never overwrite each other.
      </p>

      <div className="mt-3">
        <Button
          size="sm"
          loading={savingContentTemplate}
          onClick={() => void onContentTemplateSubmit()}
        >
          Save content template
        </Button>
      </div>
    </form>
  );
}

function SampleTab({
  details,
  sample,
  loading,
  error,
  saveError,
  sampleForm,
  onSampleSubmit,
  savingSample,
}: {
  details: ComponentTypeDetailsDto | null;
  sample: TemplateAssetDto | null;
  loading: boolean;
  error: ApplicationError[] | null;
  saveError: ApplicationError[] | null;
  sampleForm: ComponentTypeTemplateProps["sampleForm"];
  onSampleSubmit: () => void;
  savingSample: boolean;
}) {
  if (error) {
    return (
      <ErrorAlert errors={error} title="Could not read the sample guide" />
    );
  }

  if (loading || !details) {
    return (
      <LoadingPanel label="Reading the sample guide" className="min-h-32" />
    );
  }

  return (
    <form onSubmit={(event) => void event.preventDefault()}>
      {saveError ? (
        <div className="mb-2">
          <ErrorAlert errors={saveError} title="The sample was not saved" />
        </div>
      ) : null}

      <div className="flex flex-wrap items-center gap-2">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Sample guide
        </p>
        <Badge color="ghost" variant="outline" size="xs">
          TXT
        </Badge>
      </div>

      <p className="mt-1 text-[9.5px] leading-relaxed text-dim">
        A plain-text example for humans and agents. The sample is not inherited,
        never rendered, and does not affect the component type&apos;s completion.
      </p>

      {!sample ? (
        <div className="mt-2">
          <EmptyState
            icon={<FileCode2 aria-hidden="true" className="size-5" />}
            title="No sample yet"
            description="Add a short example of the source file this type produces. It is guidance only; the content template still owns rendering."
            className="py-6"
          />
        </div>
      ) : null}

      <label
        htmlFor="component-type-sample"
        className="mt-3 block text-[9.5px] text-dim"
      >
        {sample ? "Edit the sample guide" : "New sample guide"}
      </label>
      <textarea
        id="component-type-sample"
        rows={12}
        {...sampleForm.register("content")}
        className="mt-1 w-full rounded-lg border border-line bg-panel-2 p-3 font-mono text-[10.5px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
      />
      {sampleForm.errors.content ? (
        <p className="mt-1 text-[9.5px] text-danger">
          {sampleForm.errors.content.message}
        </p>
      ) : null}

      <p className="mt-2 text-[9.5px] leading-relaxed text-dim">
        Saving uses SHA-256 concurrency: a stale write is rejected with 409 so
        concurrent edits never overwrite each other.
      </p>

      <div className="mt-3">
        <Button
          size="sm"
          loading={savingSample}
          onClick={() => void onSampleSubmit()}
        >
          {sample ? "Save sample" : "Create sample"}
        </Button>
      </div>
    </form>
  );
}

function PlaceholdersTab({
  details,
  loading,
  editing,
  setEditing,
  placeholdersForm,
  onPlaceholdersSubmit,
  savingPlaceholders,
}: {
  details: ComponentTypeDetailsDto | null;
  loading: boolean;
  editing: boolean;
  setEditing: (editing: boolean) => void;
  placeholdersForm: ComponentTypeTemplateProps["placeholdersForm"];
  onPlaceholdersSubmit: () => void;
  savingPlaceholders: boolean;
}) {
  if (loading || !details) {
    return (
      <LoadingPanel label="Reading the placeholders" className="min-h-32" />
    );
  }

  const placeholders = details.effectivePlaceholders;
  const declared = details.placeholders;

  if (!editing && placeholders.length === 0) {
    return (
      <div>
        <EmptyState
          title="No placeholders"
          description="This component type does not declare placeholders and inherits none from a base type."
          className="py-8"
          action={
            <Button size="sm" onClick={() => setEditing(true)}>
              Declare placeholders
            </Button>
          }
        />
      </div>
    );
  }

  if (editing) {
    return (
      <PlaceholdersEditor
        declaredCount={declared.length}
        setEditing={setEditing}
        placeholdersForm={placeholdersForm}
        onPlaceholdersSubmit={onPlaceholdersSubmit}
        savingPlaceholders={savingPlaceholders}
      />
    );
  }

  const declaredIds = new Set(declared.map((item) => item.id));

  return (
    <div>
      <div className="flex items-center justify-between gap-2">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Effective placeholders
        </p>
        <Button
          size="xs"
          variant="ghost"
          icon={<Pencil aria-hidden="true" className="size-3" />}
          onClick={() => setEditing(true)}
        >
          Edit placeholders
        </Button>
      </div>
      <div className="mt-2 flex flex-wrap gap-1.5">
        {placeholders.map((placeholder) => (
          <span
            key={placeholder.id}
            className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 text-[9px] text-muted"
            title={placeholder.name}
          >
            {placeholder.id} · {placeholder.valueType}
            {placeholder.many ? " · many" : ""}
            {declaredIds.has(placeholder.id) ? "" : " · inherited"}
          </span>
        ))}
      </div>

      {declared.length > 0 ? (
        <div className="mt-4 space-y-2">
          <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
            Declared here
          </p>
          {declared.map((placeholder) => (
            <PlaceholderCard key={placeholder.id} placeholder={placeholder} />
          ))}
        </div>
      ) : null}

      <p className="mt-3 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
        Editing replaces the declared placeholders in one update; inherited
        placeholders stay owned by the base type. Components keep their values
        only while the placeholder id still exists.
      </p>
    </div>
  );
}

function PlaceholderCard({
  placeholder,
}: {
  placeholder: ComponentTypeDetailsDto["placeholders"][number];
}) {
  return (
    <div className="rounded-lg bg-soft px-2.5 py-2">
      <div className="flex flex-wrap items-baseline gap-2">
        <strong className="text-[11px] font-semibold text-ink">
          {placeholder.id}
        </strong>
        <span className="text-[9.5px] text-dim">{placeholder.name}</span>
        <Badge color="ghost" variant="outline" size="xs">
          {placeholder.valueType}
        </Badge>
        {placeholder.many ? (
          <Badge color="ghost" variant="outline" size="xs">
            many
          </Badge>
        ) : null}
      </div>
      {placeholder.fields.length > 0 ? (
        <ul className="mt-1.5 space-y-1">
          {placeholder.fields.map((field) => (
            <PlaceholderFieldRow key={field.id} field={field} depth={1} />
          ))}
        </ul>
      ) : null}
    </div>
  );
}

function PlaceholdersEditor({
  setEditing,
  placeholdersForm,
  onPlaceholdersSubmit,
  savingPlaceholders,
}: {
  declaredCount: number;
  setEditing: (editing: boolean) => void;
  placeholdersForm: ComponentTypeTemplateProps["placeholdersForm"];
  onPlaceholdersSubmit: () => void;
  savingPlaceholders: boolean;
}) {
  const { register, control, errors } = placeholdersForm;
  const { fields, append, remove } = useFieldArray({
    control,
    name: "placeholders",
  });

  return (
    <form onSubmit={(event) => void event.preventDefault()}>
      <div className="mb-2 flex items-center justify-between">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Declared placeholders ({fields.length})
        </p>
        <Button
          size="xs"
          variant="outline"
          icon={<Plus aria-hidden="true" className="size-3" />}
          onClick={() =>
            append({
              id: "",
              name: "",
              valueType: "text",
              many: false,
              fields: [],
            })
          }
        >
          Add placeholder
        </Button>
      </div>

      {fields.map((field, index) => (
        <PlaceholderRow
          key={field.id}
          index={index}
          register={register}
          control={control}
          errors={errors}
          onRemove={() => remove(index)}
        />
      ))}

      {fields.length === 0 ? (
        <p className="py-2 text-center text-[10px] text-dim">
          No declared placeholders. Add one to bind values onto components.
        </p>
      ) : null}

      <div className="mt-3 flex gap-2">
        <Button
          size="sm"
          loading={savingPlaceholders}
          onClick={() => void onPlaceholdersSubmit()}
        >
          Save placeholders
        </Button>
        <Button size="sm" variant="outline" onClick={() => setEditing(false)}>
          Cancel
        </Button>
      </div>
    </form>
  );
}

function PlaceholderRow({
  index,
  register,
  control,
  errors,
  onRemove,
}: {
  index: number;
  register: UseFormRegister<UpdateComponentTypePlaceholdersRequest>;
  control: Control<UpdateComponentTypePlaceholdersRequest>;
  errors: FieldErrors<UpdateComponentTypePlaceholdersRequest>;
  onRemove: () => void;
}) {
  const valueType =
    useWatch({
      control,
      name: path("placeholders", index, "valueType"),
    }) ?? "text";
  const rowError = errorAt(errors, ["placeholders", index]);

  return (
    <div className="mb-2 rounded-lg border border-line bg-soft px-2.5 py-2">
      <div className="flex flex-wrap items-end gap-2">
        <label className="min-w-28 flex-1">
          <span className="block text-[8.5px] text-dim uppercase">Id</span>
          <input
            type="text"
            {...register(path("placeholders", index, "id"))}
            className="mt-0.5 h-7 w-full rounded-md border border-line bg-panel-2 px-2 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
          />
        </label>
        <label className="min-w-32 flex-[2]">
          <span className="block text-[8.5px] text-dim uppercase">Name</span>
          <input
            type="text"
            {...register(path("placeholders", index, "name"))}
            className="mt-0.5 h-7 w-full rounded-md border border-line bg-panel-2 px-2 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
          />
        </label>
        <label>
          <span className="block text-[8.5px] text-dim uppercase">
            Value type
          </span>
          <select
            {...register(path("placeholders", index, "valueType"))}
            className="mt-0.5 h-7 rounded-md border border-line bg-panel-2 px-1.5 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
          >
            {PLACEHOLDER_VALUE_TYPES.map((valueType) => (
              <option key={valueType} value={valueType}>
                {valueType}
              </option>
            ))}
          </select>
        </label>
        <label className="flex items-center gap-1 pb-1 text-[9.5px] text-muted">
          <input
            type="checkbox"
            {...register(path("placeholders", index, "many"))}
            className="size-3 accent-[color:var(--cw-accent)]"
          />
          many
        </label>
        <Button
          size="xs"
          variant="ghost"
          onClick={onRemove}
          title="Remove this placeholder"
        >
          <Trash2 aria-hidden="true" className="size-3" />
        </Button>
      </div>

      {rowError ? (
        <ul className="mt-1 space-y-0.5 text-[9.5px] text-danger">
          {typeof rowError === "string" ? (
            <li>{rowError}</li>
          ) : (
            <>
              {typeof rowError?.id?.message === "string" ? (
                <li>{rowError.id.message}</li>
              ) : null}
              {typeof rowError?.name?.message === "string" ? (
                <li>{rowError.name.message}</li>
              ) : null}
              {typeof rowError?.fields?.message === "string" ? (
                <li>{rowError.fields.message}</li>
              ) : null}
            </>
          )}
        </ul>
      ) : null}

      {valueType === "record" ? (
        <FieldsEditor
          control={control}
          register={register}
          errors={errors}
          basePath={path("placeholders", index, "fields")}
          depth={1}
        />
      ) : null}
    </div>
  );
}

function FieldsEditor({
  control,
  register,
  errors,
  basePath,
  depth,
}: {
  control: Control<UpdateComponentTypePlaceholdersRequest>;
  register: UseFormRegister<UpdateComponentTypePlaceholdersRequest>;
  errors: FieldErrors<UpdateComponentTypePlaceholdersRequest>;
  basePath: string;
  depth: number;
}) {
  const { fields, append, remove } = useFieldArray({
    control,
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    name: basePath as any,
  });
  const listError = errorAt(
    errors,
    basePath.split(".").map((segment) => (/^\d+$/.test(segment) ? Number(segment) : segment)),
  );

  return (
    <div className="mt-2 rounded-lg bg-panel-2 px-2.5 py-2">
      <div className="flex items-center justify-between">
        <p className="text-[8.5px] text-dim uppercase">Record fields</p>
        {depth < 8 ? (
          <Button
            size="xs"
            variant="ghost"
            icon={<Plus aria-hidden="true" className="size-3" />}
            onClick={() =>
              append({
                id: "",
                valueType: "text",
                name: null,
                required: true,
                many: false,
                fields: [],
              })
            }
          >
            Add field
          </Button>
        ) : null}
      </div>

      {typeof listError === "string" ? (
        <p className="mt-1 text-[9.5px] text-danger">{listError}</p>
      ) : null}

      {fields.map((field, fieldIndex) => (
        <FieldRow
          key={field.id}
          basePath={`${basePath}.${fieldIndex}`}
          register={register}
          control={control}
          errors={errors}
          depth={depth}
          onRemove={() => remove(fieldIndex)}
        />
      ))}
    </div>
  );
}

function FieldRow({
  basePath,
  register,
  control,
  errors,
  depth,
  onRemove,
}: {
  basePath: string;
  register: UseFormRegister<UpdateComponentTypePlaceholdersRequest>;
  control: Control<UpdateComponentTypePlaceholdersRequest>;
  errors: FieldErrors<UpdateComponentTypePlaceholdersRequest>;
  depth: number;
  onRemove: () => void;
}) {
  const valueType =
    useWatch({ control, name: path(`${basePath}.valueType`) }) ?? "text";
  const segments = basePath.split(".").map((segment) =>
    /^\d+$/.test(segment) ? Number(segment) : segment,
  );
  const rowError = errorAt(errors, segments);

  return (
    <div className="mb-1.5 rounded-md border border-line bg-soft px-2 py-1.5">
      <div className="flex flex-wrap items-end gap-2">
        <label className="min-w-24 flex-1">
          <span className="block text-[8px] text-dim uppercase">Field id</span>
          <input
            type="text"
            {...register(path(`${basePath}.id`))}
            className="mt-0.5 h-6 w-full rounded-md border border-line bg-panel-2 px-1.5 font-mono text-[10px] text-ink focus:border-brand/60 focus:outline-none"
          />
        </label>
        <label>
          <span className="block text-[8px] text-dim uppercase">Type</span>
          <select
            {...register(path(`${basePath}.valueType`))}
            className="mt-0.5 h-6 rounded-md border border-line bg-panel-2 px-1 text-[10px] text-ink focus:border-brand/60 focus:outline-none"
          >
            {PLACEHOLDER_VALUE_TYPES.map((valueType) => (
              <option key={valueType} value={valueType}>
                {valueType}
              </option>
            ))}
          </select>
        </label>
        <label className="flex items-center gap-1 pb-0.5 text-[9px] text-muted">
          <input
            type="checkbox"
            {...register(path(`${basePath}.required`))}
            className="size-3 accent-[color:var(--cw-accent)]"
          />
          required
        </label>
        <label className="flex items-center gap-1 pb-0.5 text-[9px] text-muted">
          <input
            type="checkbox"
            {...register(path(`${basePath}.many`))}
            className="size-3 accent-[color:var(--cw-accent)]"
          />
          many
        </label>
        <Button
          size="xs"
          variant="ghost"
          onClick={onRemove}
          title="Remove this field"
        >
          <Trash2 aria-hidden="true" className="size-3" />
        </Button>
      </div>

      {rowError ? (
        <p className="mt-1 text-[9px] text-danger">
          {typeof rowError === "string"
            ? rowError
            : typeof rowError?.id?.message === "string"
              ? rowError.id.message
              : typeof rowError?.fields?.message === "string"
                ? rowError.fields.message
                : undefined}
        </p>
      ) : null}

      {valueType === "record" ? (
        <FieldsEditor
          control={control}
          register={register}
          errors={errors}
          basePath={`${basePath}.fields`}
          depth={depth + 1}
        />
      ) : null}
    </div>
  );
}

// Dynamic runtime paths for the recursive placeholders form; RHF's template-literal
// path unions cannot express the recursion, so the path is intentionally untyped.
// eslint-disable-next-line @typescript-eslint/no-explicit-any
function path(...segments: Array<string | number>): any {
  return segments.join(".");
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function errorAt(root: unknown, segments: Array<string | number>): any {
  let current: unknown = root;
  for (const segment of segments) {
    if (!current || typeof current !== "object") {
      return undefined;
    }

    current = (current as Record<string, unknown>)[segment];
  }

  if (!current || typeof current !== "object") {
    return typeof current === "string" ? current : undefined;
  }

  const record = current as Record<string, unknown>;
  return typeof record.message === "string" ? record.message : current;
}


function PlaceholderFieldRow({
  field,
  depth,
}: {
  field: DeclaredFieldDto;
  depth: number;
}) {
  return (
    <li
      style={{ marginInlineStart: `${(depth - 1) * 10}px` }}
      className="text-[9.5px] text-dim"
    >
      <span className="font-mono text-[9.5px] text-muted">{field.id}</span>
      <span className="text-dim"> · {field.valueType}</span>
      {field.required === false ? <span className="text-dim"> · optional</span> : null}
      {field.many ? <span className="text-dim"> · many</span> : null}
      {field.fields.length > 0 ? (
        <ul className="mt-1 space-y-1">
          {field.fields.map((nested) => (
            <PlaceholderFieldRow key={nested.id} field={nested} depth={depth + 1} />
          ))}
        </ul>
      ) : null}
    </li>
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

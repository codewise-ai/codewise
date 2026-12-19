import { ChevronRight, FileText } from "lucide-react";
import { Link } from "react-router-dom";

import type {
  ComponentDto,
  ComponentTypeDetailsDto,
  TemplateAssetDto,
} from "@/modules/software-architecture";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import { SpecificationEditor } from "@/modules/shared/presentation/components/ui";
import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import { cn } from "@/modules/shared/presentation/utils/cn";
import type { AssetItem, AssetTab } from "../../hooks/useAssetsLogic";
import { shortHash } from "../../utils/format";

export interface AssetsTemplateProps {
  items: AssetItem[];
  selected: AssetItem | null;
  onSelect: (id: string) => void;
  tab: AssetTab;
  onTabChange: (tab: AssetTab) => void;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationError: ApplicationError[] | null;
  specificationSaveError: ApplicationError[] | null;
  savingSpecification: boolean;
  saveSpecification: (input: UpdateSpecificationRequest) => Promise<boolean>;
  details: ComponentTypeDetailsDto | null;
  component: ComponentDto | null;
  pathTemplate: TemplateAssetDto | null;
  contentTemplate: TemplateAssetDto | null;
  sample: TemplateAssetDto | null;
  templatesLoading: boolean;
  templateError: ApplicationError[] | null;
  sampleLoading: boolean;
  sampleError: ApplicationError[] | null;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function AssetsTemplate({
  items,
  selected,
  onSelect,
  tab,
  onTabChange,
  specification,
  specificationLoading,
  specificationError,
  specificationSaveError,
  savingSpecification,
  saveSpecification,
  details,
  component,
  pathTemplate,
  contentTemplate,
  sample,
  templatesLoading,
  templateError,
  sampleLoading,
  sampleError,
  loading,
  modelLoaded,
  errors,
}: AssetsTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the model assets" />;
  }

  return (
    <div className="space-y-4">
      <PageHeader
        title="Assets"
        description="Files that live next to the model item - not inside the source tree."
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to={ROUTES.WORKSPACE.ROOT} className="hover:text-ink">
              Workspace
            </Link>
            <span>/</span>
            <span className="text-ink">Assets</span>
          </>
        }
        actions={
          <>
            <label className="flex h-8 items-center gap-2 text-[10.5px] font-semibold text-dim">
              Model item
              <select
                value={selected?.id ?? ""}
                onChange={(event) => onSelect(event.target.value)}
                aria-label="Select a model item"
                className="h-7 max-w-[340px] rounded-lg border border-line bg-panel-2 px-1.5 text-[10.5px] text-muted focus:border-brand/60 focus:outline-none"
              >
                {(["Component types", "Components"] as const).map(
                  (group) => {
                  const options = items.filter((item) => item.group === group);
                  if (options.length === 0) {
                    return null;
                  }

                  return (
                    <optgroup key={group} label={group}>
                      {options.map((item) => (
                        <option key={item.id} value={item.id}>
                          {item.label}
                        </option>
                      ))}
                    </optgroup>
                  );
                })}
              </select>
            </label>
            {selected ? (
              <Link
                to={selected.openHref}
                className="inline-flex h-8 items-center gap-1.5 rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-ink transition hover:border-brand/40"
              >
                Open item
                <ChevronRight aria-hidden="true" className="size-3" />
              </Link>
            ) : null}
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the assets" />
      ) : null}
      {templateError ? (
        <ErrorAlert errors={templateError} title="Could not read the templates" />
      ) : null}
      {sampleError ? (
        <ErrorAlert errors={sampleError} title="Could not read the sample" />
      ) : null}

      {!selected ? (
        <EmptyState
          title="No model item"
          description="The architecture model is empty, so there are no assets to show."
        />
      ) : (
        <>
          <div className="grid items-start gap-3 lg:grid-cols-[1fr_1.55fr]">
            <SectionCard
              title="Assets"
              actions={
                <Badge color="ghost" variant="outline">
                  {selected.kind === "component-type" ? 4 : 2}
                </Badge>
              }
            >
              <div className="space-y-1">
                <AssetRow
                  active={tab === "specification"}
                  badge="MD"
                  title="Specification"
                  meta={
                    specification?.content
                      ? `Markdown · ${specification.content.length.toLocaleString(
                          "en-US",
                        )} chars`
                      : "No specification yet"
                  }
                  onClick={() => onTabChange("specification")}
                />
                {selected.kind === "component-type" ? (
                  <>
                    <AssetRow
                      active={tab === "path-template"}
                      badge="TPL"
                      title="Path template"
                      meta={
                        pathTemplate
                          ? `sha-256 ${shortHash(pathTemplate.sha256)}`
                          : details?.effectiveFilePathTemplate
                            ? "inherited template"
                            : "Not set"
                      }
                      onClick={() => onTabChange("path-template")}
                    />
                    <AssetRow
                      active={tab === "content-template"}
                      badge="SBN"
                      title="Content template"
                      meta={
                        contentTemplate
                          ? `${contentTemplate.content.length.toLocaleString(
                              "en-US",
                            )} chars · sha-256 ${shortHash(
                              contentTemplate.sha256,
                            )}`
                          : "Not set"
                      }
                      onClick={() => onTabChange("content-template")}
                    />
                    <AssetRow
                      active={tab === "sample"}
                      badge="TXT"
                      title="Sample guide"
                      meta={
                        sample
                          ? `${sample.content.length.toLocaleString(
                              "en-US",
                            )} chars · sha-256 ${shortHash(sample.sha256)}`
                          : "Not set"
                      }
                      onClick={() => onTabChange("sample")}
                    />
                  </>
                ) : null}
                {selected.kind === "component" ? (
                  <AssetRow
                    active={tab === "placeholder-values"}
                    badge="VAL"
                    title="Placeholder values"
                    meta={`${
                      component?.placeholderValues.length ?? 0
                    } stored values`}
                    onClick={() => onTabChange("placeholder-values")}
                  />
                ) : null}
              </div>
              <p className="mt-3 rounded-lg bg-soft px-3 py-2.5 text-[9.5px] leading-relaxed text-dim">
                Assets live beside the model. Editing a template happens on the
                component type page; specifications are editable here.
              </p>
            </SectionCard>

            <SectionCard
              title={
                tab === "specification"
                  ? "Specification"
                  : tab === "path-template"
                    ? "Path template"
                    : tab === "content-template"
                      ? "Content template"
                      : tab === "sample"
                        ? "Sample guide"
                        : "Placeholder values"
              }
            >
              {tab === "specification" ? (
                <SpecificationEditor
                  document={specification}
                  loading={specificationLoading}
                  errors={specificationError}
                  saving={savingSpecification}
                  saveError={specificationSaveError}
                  onSave={saveSpecification}
                />
              ) : tab === "path-template" ? (
                <TemplatePreview
                  loading={templatesLoading}
                  asset={pathTemplate}
                  fallback={details?.effectiveFilePathTemplate ?? null}
                  fallbackLabel="Effective path template"
                  empty="Neither this type nor its ancestors define a path template."
                  note="Edit the local path template on the component type page."
                  openHref={selected.openHref}
                />
              ) : tab === "content-template" ? (
                <TemplatePreview
                  loading={templatesLoading}
                  asset={contentTemplate}
                  fallback={null}
                  fallbackLabel=""
                  empty="Neither this type nor its ancestors define a content template."
                  note="Edit the content template on the component type page."
                  openHref={selected.openHref}
                />
              ) : tab === "sample" ? (
                <TemplatePreview
                  loading={sampleLoading}
                  asset={sample}
                  fallback={null}
                  fallbackLabel=""
                  empty="This component type has no sample guide."
                  emptyTitle="No sample"
                  loadingLabel="Reading the sample"
                  note="Plain text guide; edit it on the component type page."
                  openHref={selected.openHref}
                />
              ) : (
                <PlaceholderValuesPreview
                  component={component}
                  openHref={selected.openHref}
                />
              )}
            </SectionCard>
          </div>

          <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
            <span className="flex items-center gap-1.5">
              <FileText aria-hidden="true" className="size-3" />
              {selected.label}
            </span>
            <span>
              {selected.kind === "component"
                ? "Component assets"
                : "Component type assets"}{" "}
              · {selected.id}
            </span>
          </div>
        </>
      )}
    </div>
  );
}

function AssetRow({
  active,
  badge,
  title,
  meta,
  onClick,
}: {
  active: boolean;
  badge: string;
  title: string;
  meta: string;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={cn(
        "flex w-full items-center gap-2.5 rounded-lg px-2.5 py-2 text-left transition",
        active ? "bg-brand-soft" : "bg-soft hover:bg-soft-2",
      )}
    >
      <span className="rounded-[5px] bg-soft-2 px-1.5 py-0.5 font-mono text-[8px] font-semibold text-muted">
        {badge}
      </span>
      <span className="min-w-0 flex-1">
        <strong className="block truncate text-[10.5px] font-semibold text-ink">
          {title}
        </strong>
        <small className="mt-0.5 block truncate text-[9px] text-dim">
          {meta}
        </small>
      </span>
    </button>
  );
}

function PlaceholderValuesPreview({
  component,
  openHref,
}: {
  component: ComponentDto | null;
  openHref: string;
}) {
  if (!component) {
    return (
      <p className="py-3 text-center text-[10.5px] text-dim">
        The component is not in the model cache.
      </p>
    );
  }

  return (
    <div>
      <p className="text-[9px] text-dim">
        Values stored beside the component &amp; type specifications.
      </p>
      {component.placeholderValues.length === 0 ? (
        <EmptyState
          icon={<FileText aria-hidden="true" className="size-5" />}
          title="No placeholder values"
          description="This component has no stored placeholder values yet."
          className="py-6"
          action={
            <Link
              to={openHref}
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[11px] font-semibold text-ink transition hover:border-brand/40"
            >
              Open component
            </Link>
          }
        />
      ) : (
        <div className="mt-2 space-y-1">
          {component.placeholderValues.map((value) => (
            <div
              key={value.id}
              className="flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2"
            >
              <span className="font-mono text-[10px] text-ink/85">
                {value.id}
              </span>
              <code
                className="ml-auto font-mono text-[8.5px] text-dim"
                title={value.sha256}
              >
                sha-256 {shortHash(value.sha256)}
              </code>
            </div>
          ))}
          <div className="flex justify-end pt-1">
            <Link
              to={openHref}
              className="inline-flex items-center gap-0.5 text-[9.5px] font-semibold text-brand hover:text-ink"
            >
              Open component to edit values
              <ChevronRight aria-hidden="true" className="size-3" />
            </Link>
          </div>
        </div>
      )}
    </div>
  );
}

function TemplatePreview({
  loading,
  asset,
  fallback,
  fallbackLabel,
  empty,
  emptyTitle = "No template",
  loadingLabel = "Reading the template",
  note,
  openHref,
}: {
  loading: boolean;
  asset: TemplateAssetDto | null;
  fallback: string | null;
  fallbackLabel: string;
  empty: string;
  emptyTitle?: string;
  loadingLabel?: string;
  note: string;
  openHref: string;
}) {
  if (loading) {
    return <LoadingPanel label={loadingLabel} className="min-h-24" />;
  }

  const content = asset?.content ?? fallback;
  if (!content) {
    return (
      <EmptyState
        icon={<FileText aria-hidden="true" className="size-5" />}
        title={emptyTitle}
        description={empty}
        className="py-6"
        action={
          <Link
            to={openHref}
            className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[11px] font-semibold text-ink transition hover:border-brand/40"
          >
            Open to edit
          </Link>
        }
      />
    );
  }

  return (
    <div>
      {fallbackLabel && !asset ? (
        <Badge color="accent" variant="outline" size="xs">
          {fallbackLabel}
        </Badge>
      ) : null}
      <pre className="mt-1 max-h-[420px] overflow-auto rounded-lg bg-soft px-2.5 py-2 font-mono text-[9.5px] leading-relaxed whitespace-pre-wrap text-ink/85">
        {content}
      </pre>
      <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
        <p className="text-[9.5px] text-dim">{note}</p>
        <Link
          to={openHref}
          className="inline-flex items-center gap-0.5 text-[9.5px] font-semibold text-brand hover:text-ink"
        >
          Open component type
          <ChevronRight aria-hidden="true" className="size-3" />
        </Link>
      </div>
    </div>
  );
}

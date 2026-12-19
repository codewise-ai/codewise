import { ChevronDown, FileCode2 } from "lucide-react";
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
import type {
  CapabilityTreeRow,
  DevelopmentCapabilityItem,
} from "../../../application/services/development-model";
import {
  componentHref,
  moduleCapabilitiesHref,
} from "../../utils/format";

export interface CapabilityFolderTemplateProps {
  moduleId: string;
  moduleName: string;
  capabilityTypeId: string;
  capabilityId: string;
  capability: DevelopmentCapabilityItem | null;
  capabilityTypeName: string;
  capabilityTypeHref: string | null;
  rows: CapabilityTreeRow[];
  slots: string[];
  loading: boolean;
  modelLoaded: boolean;
  moduleFound: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
}

export function CapabilityFolderTemplate({
  moduleId,
  moduleName,
  capabilityTypeId,
  capabilityId,
  capability,
  capabilityTypeName,
  capabilityTypeHref,
  rows,
  slots,
  loading,
  modelLoaded,
  moduleFound,
  errors,
  onRetry,
}: CapabilityFolderTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the capability" />;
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

  if (!capability) {
    return (
      <EmptyState
        title="Capability not found"
        description={`No capability with the id “${capabilityId}” exists in the capability type “${capabilityTypeId}” of this module.`}
        action={
          <Link
            to={moduleCapabilitiesHref(moduleId)}
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[10.5px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to capabilities
          </Link>
        }
      />
    );
  }

  const componentCount = capability.components.length;
  const slotLabel =
    slots.length > 0
      ? ` · slot${slots.length === 1 ? "" : "s"} ${slots.join(", ")}`
      : "";

  return (
    <div className="space-y-4">
      <PageHeader
        title={capability.name}
        description={`${capabilityTypeName} · ${componentCount} ${
          componentCount === 1 ? "component" : "components"
        }${slotLabel}`}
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
            <Link to={moduleCapabilitiesHref(moduleId)} className="hover:text-ink">
              Capabilities
            </Link>
            <span>/</span>
            <span className="text-ink">{capability.name}</span>
          </>
        }
        actions={
          <>
            <Link
              to={moduleCapabilitiesHref(moduleId)}
              className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
            >
              ← Capabilities
            </Link>
            {capabilityTypeHref ? (
              <Link
                to={capabilityTypeHref}
                className="inline-flex h-8 items-center rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
              >
                Open type ↗
              </Link>
            ) : null}
          </>
        }
      />

      {errors ? (
        <ErrorAlert
          errors={errors}
          title="Could not load the capability"
          onRetry={onRetry}
        />
      ) : null}

      <SectionCard
        title="Folder structure"
        description="Built from the component source paths"
      >
        {rows.length === 0 ? (
          <p className="py-4 text-center text-[10.5px] text-dim">
            No components are assigned to this capability yet.
          </p>
        ) : (
          <div className="rounded-lg border border-line-2 bg-canvas px-2.5 py-2">
            {rows.map((row, index) => {
              const key = `${row.kind}:${row.path}:${
                row.component?.componentId ?? ""
              }:${row.component?.slotId ?? ""}:${index}`;

              if (row.kind === "folder") {
                return (
                  <div
                    key={key}
                    className="flex items-center gap-1.5 py-0.5 font-mono text-[10px] text-muted"
                    style={{ paddingLeft: `${row.depth * 18}px` }}
                  >
                    <ChevronDown
                      aria-hidden="true"
                      className="size-3 shrink-0 text-dim"
                    />
                    <span className="truncate">{row.name}/</span>
                  </div>
                );
              }

              const component = row.component;
              const canLink =
                component !== undefined &&
                component.layerId !== "" &&
                component.componentTypeId !== "";
              const fileLabel = (
                <span className="flex min-w-0 items-center gap-1.5">
                  <FileCode2
                    aria-hidden="true"
                    className="size-3 shrink-0 text-dim"
                  />
                  <span className="truncate font-mono text-[10px] text-ink">
                    {row.name}
                  </span>
                </span>
              );

              return (
                <div
                  key={key}
                  className="py-1"
                  style={{ paddingLeft: `${row.depth * 18 + 16}px` }}
                >
                  {component && canLink ? (
                    <Link
                      to={componentHref(
                        moduleId,
                        component.layerId,
                        component.componentTypeId,
                        component.componentId,
                      )}
                      className="inline-flex max-w-full hover:text-brand"
                    >
                      {fileLabel}
                    </Link>
                  ) : (
                    <span className="inline-flex max-w-full">{fileLabel}</span>
                  )}

                  {component ? (
                    <div className="mt-1 flex flex-wrap items-center gap-1.5">
                      <code className="rounded border border-brand/15 bg-brand-soft px-1.5 py-[1px] font-mono text-[8.5px] text-brand">
                        id: {component.componentId}
                      </code>
                      {component.componentTypeName ? (
                        <Badge color="info" variant="soft" size="xs">
                          {component.componentTypeName}
                        </Badge>
                      ) : null}
                      <Badge color="secondary" variant="soft" size="xs">
                        {component.boundaryName}
                      </Badge>
                    </div>
                  ) : null}
                </div>
              );
            })}
          </div>
        )}
      </SectionCard>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>Only the selected capability is shown</span>
        <span>
          Each file shows its component id, component type and boundary
        </span>
      </div>
    </div>
  );
}

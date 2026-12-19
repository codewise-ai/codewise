import { Link } from "react-router-dom";
import { Eye, Pencil, Trash2 } from "lucide-react";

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
  CapabilitySlotDto,
  CapabilityTypeDto,
  ComponentPreviewDto,
  ModuleDto,
} from "../../../application/model/dtos/architecture-design";
import { CapabilitySlotDialog } from "../organisms/CapabilitySlotDialog";
import { ComponentPreviewDialog } from "../organisms/ComponentPreviewDialog";
import type { SlotDialogState } from "../../hooks/useCapabilityTypeLogic";
import type {
  CreateCapabilitySlotRequest,
  ComponentTypeOption,
  SlotPreviewInput,
} from "../../../application/model/vms/slot";
import { capabilityTypesListHref } from "../../utils/format";
import {
  CAPABILITY_CARDINALITIES,
  type CapabilityCardinality,
} from "../../../application/model/vms/creation";

export interface CapabilityTypeTemplateProps {
  moduleId: string;
  capabilityTypeId: string;
  module: ModuleDto | null;
  capabilityType: CapabilityTypeDto | null;
  componentTypeOptions: ComponentTypeOption[];
  slotDialog: SlotDialogState;
  openCreateSlot: () => void;
  openEditSlot: (slot: CapabilitySlotDto) => void;
  closeSlotDialog: () => void;
  saveSlot: (input: CreateCapabilitySlotRequest) => Promise<boolean>;
  deleteSlot: (slotId: string) => Promise<boolean>;
  savingSlot: boolean;
  slotSaveError: ApplicationError[] | null;
  previewSlot: (input: SlotPreviewInput) => void;
  closeSlotPreview: () => void;
  slotPreviewTitle: string | null;
  slotPreview: ComponentPreviewDto | null;
  slotPreviewLoading: boolean;
  slotPreviewErrors: ApplicationError[] | null;
  updateCardinality: (cardinality: CapabilityCardinality) => Promise<boolean>;
  savingCardinality: boolean;
  cardinalitySaveError: ApplicationError[] | null;
  loading: boolean;
  modelLoaded: boolean;
  errors: ApplicationError[] | null;
}

export function CapabilityTypeTemplate({
  moduleId,
  capabilityTypeId,
  module,
  capabilityType,
  componentTypeOptions,
  slotDialog,
  openCreateSlot,
  openEditSlot,
  closeSlotDialog,
  saveSlot,
  deleteSlot,
  savingSlot,
  slotSaveError,
  previewSlot,
  closeSlotPreview,
  slotPreviewTitle,
  slotPreview,
  slotPreviewLoading,
  slotPreviewErrors,
  updateCardinality,
  savingCardinality,
  cardinalitySaveError,
  loading,
  modelLoaded,
  errors,
}: CapabilityTypeTemplateProps) {
  if (loading && !modelLoaded) {
    return <LoadingPanel label="Reading the capability type" />;
  }

  if (modelLoaded && (!module || !capabilityType)) {
    return (
      <EmptyState
        title="Capability type not found"
        description={`No capability type with the id “${capabilityTypeId}” exists in this module.`}
        action={
          <Link
            to={capabilityTypesListHref(moduleId)}
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to capability types
          </Link>
        }
      />
    );
  }

  if (!module || !capabilityType) {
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
        title={capabilityType.name}
        description={`${capabilityType.slots.length} slots · cardinality ${capabilityType.cardinality}.`}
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
            <Link
              to={capabilityTypesListHref(moduleId)}
              className="hover:text-ink"
            >
              Capability types
            </Link>
            <span>/</span>
            <span className="text-ink">{capabilityType.name}</span>
          </>
        }
        actions={
          <>
            <Button
              variant="ghost"
              size="sm"
              disabled
              title="Renaming a capability type has no backend endpoint yet"
            >
              Update
            </Button>
            <Button
              variant="ghost"
              size="sm"
              disabled
              title="Assets arrive with the assets phase"
            >
              Assets ↗
            </Button>
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the model" />
      ) : null}

      <div className="flex flex-wrap items-center gap-2 rounded-lg border border-line bg-panel px-3 py-2">
        <label
          htmlFor="capability-type-cardinality"
          className="text-[9px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Cardinality
        </label>
        <select
          id="capability-type-cardinality"
          value={capabilityType.cardinality}
          disabled={savingCardinality}
          onChange={(event) => void updateCardinality(event.target.value as CapabilityCardinality)}
          className="h-7 rounded-lg border border-line bg-panel-2 px-2 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none disabled:opacity-50"
        >
          {CAPABILITY_CARDINALITIES.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </select>
        {cardinalitySaveError ? (
          <ErrorAlert
            errors={cardinalitySaveError}
            title="Could not update cardinality"
          />
        ) : null}
      </div>

      <div className="grid items-start gap-3">
        <SectionCard
          title="Slots"
          actions={
            <>
              <Badge color="ghost" variant="outline">
                {capabilityType.slots.length}
              </Badge>
              <Button
                size="xs"
                variant="ghost"
                disabled={componentTypeOptions.length === 0}
                title={
                  componentTypeOptions.length === 0
                    ? "Create a component type before adding slots"
                    : undefined
                }
                onClick={openCreateSlot}
              >
                + New slot
              </Button>
            </>
          }
        >
          {slotSaveError ? (
            <div className="mb-2">
              <ErrorAlert errors={slotSaveError} title="Could not save the slot" />
            </div>
          ) : null}

          {capabilityType.slots.length === 0 ? (
            <p className="py-3 text-center text-[10.5px] text-dim">
              No slots on this capability type.
            </p>
          ) : (
            <div className="space-y-1">
              {capabilityType.slots.map((slot, index) => {
                const filled = capabilityType.capabilities.filter(
                  (capability) =>
                    capability.components.some(
                      (component) => component.slotId === slot.id,
                    ),
                ).length;

                return (
                  <div
                    key={slot.id}
                    className="flex items-center gap-2.5 rounded-lg bg-soft px-2.5 py-2"
                  >
                    <span className="grid size-5 shrink-0 place-items-center rounded-md bg-brand-soft font-mono text-[9px] font-semibold text-brand">
                      {index + 1}
                    </span>
                    <span className="min-w-0 flex-1">
                      <strong className="block truncate text-[11px] font-semibold">
                        {slot.id}
                      </strong>
                      <small className="mt-0.5 block text-[9px] text-dim">
                        {slot.optional ? "optional" : "required"} · requires{" "}
                        {slot.componentType.name}
                        {slot.placeholderValues.length > 0
                          ? ` · forces ${slot.placeholderValues
                              .map((value) => value.id)
                              .join(", ")}`
                          : ""}
                      </small>
                    </span>
                    <span className="flex shrink-0 gap-0.5">
                      <Button
                        size="xs"
                        variant="ghost"
                        title="Preview component"
                        onClick={() => {
                          const option =
                            componentTypeOptions.find(
                              (item) => item.key === slot.componentType.key,
                            ) ??
                            componentTypeOptions.find(
                              (item) => item.id === slot.componentType.id,
                            );
                          if (!option) {
                            return;
                          }

                          previewSlot({
                            layerId: option.layerId,
                            componentTypeId: option.id,
                            componentTypeName: option.name,
                            componentId: slot.id,
                            componentName: slot.componentType.name,
                            placeholderValues: Object.fromEntries(
                              slot.placeholderValues.map((value) => [
                                value.id,
                                value.content,
                              ]),
                            ),
                          });
                        }}
                      >
                        <Eye aria-hidden="true" className="size-3" />
                      </Button>
                      <Button
                        size="xs"
                        variant="ghost"
                        title="Edit slot"
                        onClick={() => openEditSlot(slot)}
                      >
                        <Pencil aria-hidden="true" className="size-3" />
                      </Button>
                      <Button
                        size="xs"
                        variant="ghost"
                        disabled={filled > 0 || savingSlot}
                        title={
                          filled > 0
                            ? "Slot is filled; capability removal is not supported yet"
                            : "Remove slot"
                        }
                        onClick={() => void deleteSlot(slot.id)}
                      >
                        <Trash2 aria-hidden="true" className="size-3" />
                      </Button>
                    </span>
                  </div>
                );
              })}
            </div>
          )}
        </SectionCard>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 text-[9.5px] text-dim">
        <span>
          capability type · {moduleId}/{capabilityType.id}
        </span>
      </div>

      {slotDialog ? (
        <CapabilitySlotDialog
          key={
            slotDialog.mode === "edit"
              ? `slot-${slotDialog.slot.id}`
              : "slot-create"
          }
          mode={slotDialog.mode}
          slot={slotDialog.mode === "edit" ? slotDialog.slot : null}
          existingSlotIds={capabilityType.slots
            .filter(
              (slot) =>
                slotDialog.mode === "create" || slot.id !== slotDialog.slot.id,
            )
            .map((slot) => slot.id)}
          componentTypeOptions={componentTypeOptions}
          saving={savingSlot}
          errors={slotSaveError}
          onSubmit={saveSlot}
          onPreview={previewSlot}
          onClose={closeSlotDialog}
        />
      ) : null}

      <ComponentPreviewDialog
        componentTypeName={slotPreviewTitle}
        preview={slotPreview}
        loading={slotPreviewLoading}
        errors={slotPreviewErrors}
        onClose={closeSlotPreview}
      />
    </div>
  );
}

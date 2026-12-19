import { useMemo, useState } from "react";
import { useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Eye } from "lucide-react";

import type { CapabilitySlotDto } from "../../../application/model/dtos/architecture-design";
import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";
import {
  createCapabilitySlotSchema,
  type CreateCapabilitySlotFormInput,
  type CreateCapabilitySlotRequest,
  type ComponentTypeOption,
  type SlotPreviewInput,
} from "../../../application/model/vms/slot";
import {
  ForcedPlaceholderEditor,
  parseForcedPlaceholderValues,
  serializeForcedPlaceholderValues,
  type ForcedPlaceholderValues,
} from "./ForcedPlaceholderEditor";

export interface CapabilitySlotDialogProps {
  mode: "create" | "edit";
  slot: CapabilitySlotDto | null;
  existingSlotIds: string[];
  componentTypeOptions: ComponentTypeOption[];
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CreateCapabilitySlotRequest) => Promise<boolean>;
  onPreview: (input: SlotPreviewInput) => void;
  onClose: () => void;
}

/** Create-or-edit dialog for a capability type slot. */
export function CapabilitySlotDialog({
  mode,
  slot,
  existingSlotIds,
  componentTypeOptions,
  saving,
  errors,
  onSubmit,
  onPreview,
  onClose,
}: CapabilitySlotDialogProps) {
  const schema = useMemo(
    () => createCapabilitySlotSchema(existingSlotIds),
    [existingSlotIds],
  );
  const initialTypeKey =
    slot?.componentType.key ?? componentTypeOptions[0]?.key ?? "";
  const initialPlaceholders =
    componentTypeOptions.find((option) => option.key === initialTypeKey)
      ?.placeholders ?? [];
  const form = useForm<CreateCapabilitySlotFormInput>({
    resolver: zodResolver(schema),
    mode: "onChange",
    defaultValues: {
      slotId: slot?.id ?? "",
      optional: slot?.optional ?? false,
      componentTypeKey: initialTypeKey,
    },
  });
  const selectedTypeKey = useWatch({
    control: form.control,
    name: "componentTypeKey",
  });
  const selectedOption = componentTypeOptions.find(
    (option) => option.key === selectedTypeKey,
  );
  const placeholders = selectedOption?.placeholders ?? [];
  const [forcedValues, setForcedValues] = useState<ForcedPlaceholderValues>(
    () =>
      parseForcedPlaceholderValues(
        initialPlaceholders,
        slot?.placeholderValues ?? [],
      ),
  );

  const hasComponentTypes = componentTypeOptions.length > 0;

  return (
    <CreateDialog
      title={mode === "create" ? "New slot" : "Edit slot"}
      description="A slot declares the component type a capability must provide. Capabilities bind a component to the slot."
      onClose={onClose}
      errors={errors}
      errorTitle="The slot was not saved"
      panelClassName="max-w-[min(1440px,97vw)]"
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        {mode === "create" ? (
          <>
            <label
              htmlFor="capability-slot-id"
              className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Slot ID
            </label>
            <input
              id="capability-slot-id"
              type="text"
              {...form.register("slotId")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
            />
            {form.formState.errors.slotId ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {form.formState.errors.slotId.message}
              </p>
            ) : null}
          </>
        ) : (
          <>
            <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
              Slot ID
            </p>
            <code className="mt-1 block font-mono text-[10.5px] text-ink/80">
              {slot?.id}
            </code>
          </>
        )}

        <label
          htmlFor="capability-slot-component-type"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Required component type
        </label>
        <select
          id="capability-slot-component-type"
          {...form.register("componentTypeKey")}
          disabled={!hasComponentTypes}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none disabled:opacity-50"
        >
          {componentTypeOptions.map((option) => (
            <option key={option.key} value={option.key}>
              {option.name} — {option.layerName} layer
            </option>
          ))}
        </select>
        {form.formState.errors.componentTypeKey ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.componentTypeKey.message}
          </p>
        ) : null}
        {!hasComponentTypes ? (
          <p className="mt-1 text-[9.5px] text-amber">
            This module has no component types yet. Create a component type
            first, then come back to add slots.
          </p>
        ) : null}

        <label className="mt-3 flex items-center gap-2 text-[10.5px] text-muted">
          <input
            type="checkbox"
            {...form.register("optional")}
            className="size-3.5 rounded border-line bg-panel-2"
          />
          Optional slot
        </label>

        <ForcedPlaceholderEditor
          placeholders={placeholders}
          values={forcedValues}
          onChange={setForcedValues}
        />

        <div className="mt-4 flex flex-wrap gap-2">
          <Button
            size="sm"
            loading={saving}
            disabled={!hasComponentTypes}
            onClick={() =>
              void form.handleSubmit(async (input) => {
                const placeholderValues = serializeForcedPlaceholderValues(
                  placeholders,
                  forcedValues,
                );
                const saved = await onSubmit({ ...input, placeholderValues });
                if (saved) {
                  onClose();
                }
              })()
            }
          >
            {mode === "create" ? "Create slot" : "Save slot"}
          </Button>
          <Button
            size="sm"
            type="button"
            variant="secondary"
            disabled={!selectedOption}
            icon={<Eye aria-hidden="true" className="size-3.5" />}
            onClick={() => {
              if (!selectedOption) {
                return;
              }

              const previewSlotId =
                mode === "edit"
                  ? slot?.id ?? "preview"
                  : form.getValues("slotId").trim() || "preview";
              onPreview({
                layerId: selectedOption.layerId,
                componentTypeId: selectedOption.id,
                componentTypeName: selectedOption.name,
                componentId: previewSlotId,
                componentName: selectedOption.name,
                placeholderValues: serializeForcedPlaceholderValues(
                  placeholders,
                  forcedValues,
                ),
              });
            }}
          >
            Preview component
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

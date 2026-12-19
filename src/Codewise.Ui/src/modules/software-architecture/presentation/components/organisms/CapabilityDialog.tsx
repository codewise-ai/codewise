import { useMemo } from "react";
import { useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type {
  CapabilityDto,
  CapabilityTypeDto,
} from "../../../application/model/dtos/architecture-design";
import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";
import {
  CapabilityFormSchema,
  type CapabilityFormInput,
  type ComponentOption,
} from "../../../application/model/vms/capability";

export interface CapabilityDialogProps {
  mode: "create" | "edit";
  capabilityType: CapabilityTypeDto;
  componentOptions: ComponentOption[];
  initial: CapabilityDto | null;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CapabilityFormInput) => Promise<boolean>;
  onClose: () => void;
}

/** Create-or-edit dialog for a capability cluster and its slot components. */
export function CapabilityDialog({
  mode,
  capabilityType,
  componentOptions,
  initial,
  saving,
  errors,
  onSubmit,
  onClose,
}: CapabilityDialogProps) {
  const form = useForm<CapabilityFormInput>({
    resolver: zodResolver(CapabilityFormSchema),
    mode: "onChange",
    defaultValues: {
      capabilityId: initial?.id ?? "",
      name: initial?.name ?? "",
      components: capabilityType.slots.map((slot) => ({
        slotId: slot.id,
        componentId:
          initial?.components.find((component) => component.slotId === slot.id)
            ?.componentId ?? "",
      })),
    },
  });

  const selectedComponents = useWatch({
    control: form.control,
    name: "components",
  });

  const optionsBySlot = useMemo(() => {
    const map = new Map<string, ComponentOption[]>();
    for (const slot of capabilityType.slots) {
      const requiredTypeKey = slot.componentType.key ?? null;
      const requiredTypeId = slot.componentType.id ?? null;
      const matches = componentOptions.filter(
        (option) =>
          (requiredTypeKey && option.componentTypeKey === requiredTypeKey) ||
          (!requiredTypeKey && option.componentTypeId === requiredTypeId),
      );
      map.set(slot.id, matches);
    }
    return map;
  }, [capabilityType.slots, componentOptions]);

  const anyComponents = optionsBySlot.size > 0;

  return (
    <CreateDialog
      title={mode === "create" ? "New capability" : "Edit capability"}
      description={`Choose the component for each slot of ${capabilityType.name}. The component must be of the slot's required type.`}
      onClose={onClose}
      errors={errors}
      errorTitle="The capability was not saved"
      panelClassName="max-w-xl"
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        {mode === "create" ? (
          <>
            <label
              htmlFor="capability-id"
              className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
            >
              Capability ID
            </label>
            <input
              id="capability-id"
              type="text"
              {...form.register("capabilityId")}
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
            />
            {form.formState.errors.capabilityId ? (
              <p className="mt-1 text-[9.5px] text-danger">
                {form.formState.errors.capabilityId.message}
              </p>
            ) : null}
          </>
        ) : (
          <>
            <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
              Capability ID
            </p>
            <code className="mt-1 block font-mono text-[10.5px] text-ink/80">
              {initial?.id}
            </code>
          </>
        )}

        <label
          htmlFor="capability-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="capability-name"
          type="text"
          {...form.register("name")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.name ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.name.message}
          </p>
        ) : null}

        <div className="mt-3 space-y-2">
          <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
            Components
          </p>
          <div className="max-h-[50vh] space-y-2 overflow-y-auto pr-1">
            {capabilityType.slots.map((slot, index) => {
              const options = optionsBySlot.get(slot.id) ?? [];
              const selected =
                selectedComponents?.[index]?.componentId ?? "";
              return (
                <label
                  key={slot.id}
                  className="block rounded-lg border border-line/70 bg-soft p-2"
                >
                  <span className="flex items-center gap-2">
                    <code className="font-mono text-[9.5px] font-semibold text-ink">
                      {slot.id}
                    </code>
                    <span className="text-[9px] text-dim">
                      {slot.optional ? "optional" : "required"} ·{" "}
                      {slot.componentType.name}
                    </span>
                  </span>
                  <select
                    {...form.register(`components.${index}.componentId`)}
                    disabled={options.length === 0}
                    aria-label={`Component for slot ${slot.id}`}
                    className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11px] text-ink focus:border-brand/60 focus:outline-none disabled:opacity-50"
                  >
                    <option value="">Not set</option>
                    {options.map((option) => (
                      <option
                        key={`${option.id}-${option.componentTypeId}`}
                        value={option.id}
                      >
                        {option.name} · {option.layerName} ·{" "}
                        {option.boundaryName}
                      </option>
                    ))}
                  </select>
                  {selected && options.length === 0 ? (
                    <span className="mt-1 block text-[9px] text-amber">
                      The selected component is not available for this slot.
                    </span>
                  ) : null}
                </label>
              );
            })}
          </div>
          {form.formState.errors.components ? (
            <p className="text-[9.5px] text-danger">
              {form.formState.errors.components.message ??
                form.formState.errors.components.root?.message}
            </p>
          ) : null}
          {!anyComponents ? (
            <p className="text-[9.5px] text-amber">
              This module has no components available for these slots yet.
            </p>
          ) : null}
        </div>

        <div className="mt-4 flex gap-2">
          <Button
            size="sm"
            loading={saving}
            onClick={() =>
              void form.handleSubmit(async (input) => {
                const saved = await onSubmit(
                  mode === "edit" && initial
                    ? { ...input, capabilityId: initial.id }
                    : input,
                );
                if (saved) {
                  onClose();
                }
              })()
            }
          >
            {mode === "create" ? "Create capability" : "Save capability"}
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

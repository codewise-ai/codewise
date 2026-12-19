import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";
import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";
import type { ModuleDto } from "../../../application/model/dtos/architecture-design";
import { CAPABILITY_CARDINALITIES } from "../../../application/model/vms/creation";

export const CreateCapabilityTypeDialogSchema = z.object({
  moduleId: z.string().min(1, "Pick a module."),
  capabilityTypeId: z
    .string()
    .trim()
    .min(1, "An identifier is required.")
    .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE),
  name: z.string().trim().min(1, "The capability type needs a name."),
  cardinality: z.enum(CAPABILITY_CARDINALITIES),
});
export type CreateCapabilityTypeFormInput = z.infer<
  typeof CreateCapabilityTypeDialogSchema
>;

export interface CreateCapabilityTypeDialogProps {
  modules: ModuleDto[];
  defaultModuleId: string;
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CreateCapabilityTypeFormInput) => Promise<boolean>;
}

/** Basic-info dialog for `POST /api/capability-types`. */
export function CreateCapabilityTypeDialog({
  modules,
  defaultModuleId,
  onClose,
  saving,
  errors,
  onSubmit,
}: CreateCapabilityTypeDialogProps) {
  const form = useForm<CreateCapabilityTypeFormInput>({
    resolver: zodResolver(CreateCapabilityTypeDialogSchema),
    mode: "onChange",
    defaultValues: {
      moduleId: defaultModuleId || modules[0]?.id || "",
      capabilityTypeId: "",
      name: "",
      cardinality: "many",
    },
  });

  return (
    <CreateDialog
      title="New capability type"
      description="Create the capability type with its basic info; slots and capabilities are added afterwards."
      onClose={onClose}
      errors={errors}
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="create-capability-type-module"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Module
        </label>
        <select
          id="create-capability-type-module"
          {...form.register("moduleId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          {modules.map((module) => (
            <option key={module.id} value={module.id}>
              {module.name}
            </option>
          ))}
        </select>
        {form.formState.errors.moduleId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.moduleId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-capability-type-id"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Capability type ID
        </label>
        <input
          id="create-capability-type-id"
          type="text"
          {...form.register("capabilityTypeId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.capabilityTypeId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.capabilityTypeId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-capability-type-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="create-capability-type-name"
          type="text"
          {...form.register("name")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.name ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.name.message}
          </p>
        ) : null}

        <label
          htmlFor="create-capability-type-cardinality"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Cardinality
        </label>
        <select
          id="create-capability-type-cardinality"
          {...form.register("cardinality")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          {CAPABILITY_CARDINALITIES.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </select>

        <div className="mt-4 flex gap-2">
          <Button
            size="sm"
            loading={saving}
            onClick={() =>
              void form.handleSubmit(async (input) => {
                const created = await onSubmit(input);
                if (created) {
                  onClose();
                }
              })()
            }
          >
            Create capability type
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

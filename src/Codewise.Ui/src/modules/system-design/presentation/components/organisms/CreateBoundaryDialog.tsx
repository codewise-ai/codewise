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

export const CreateBoundaryDialogSchema = z.object({
  boundaryId: z
    .string()
    .trim()
    .min(1, "An identifier is required.")
    .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE),
  name: z.string().trim().min(1, "The boundary needs a name."),
});
export type CreateBoundaryFormInput = z.infer<
  typeof CreateBoundaryDialogSchema
>;

export interface CreateBoundaryDialogProps {
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CreateBoundaryFormInput) => Promise<boolean>;
}

/** Basic-info dialog for `POST /api/boundaries`. */
export function CreateBoundaryDialog({
  onClose,
  saving,
  errors,
  onSubmit,
}: CreateBoundaryDialogProps) {
  const form = useForm<CreateBoundaryFormInput>({
    resolver: zodResolver(CreateBoundaryDialogSchema),
    mode: "onChange",
    defaultValues: {
      boundaryId: "",
      name: "",
    },
  });

  return (
    <CreateDialog
      title="New boundary"
      description="Create the boundary with its basic info; dependencies are edited on the boundary page."
      onClose={onClose}
      errors={errors}
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="create-boundary-id"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Boundary ID
        </label>
        <input
          id="create-boundary-id"
          type="text"
          {...form.register("boundaryId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.boundaryId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.boundaryId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-boundary-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="create-boundary-name"
          type="text"
          {...form.register("name")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.name ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.name.message}
          </p>
        ) : null}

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
            Create boundary
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

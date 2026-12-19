import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import {
  RenameArchitectureSchema,
  type RenameArchitectureRequest,
} from "../../../application/model/vms/creation";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";

export interface RenameArchitectureDialogProps {
  architectureId: string;
  initialName: string;
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: RenameArchitectureRequest) => Promise<boolean>;
}

/** Renames an architecture; the id and every reference to it stay the same. */
export function RenameArchitectureDialog({
  architectureId,
  initialName,
  onClose,
  saving,
  errors,
  onSubmit,
}: RenameArchitectureDialogProps) {
  const form = useForm<RenameArchitectureRequest>({
    resolver: zodResolver(RenameArchitectureSchema),
    mode: "onChange",
    defaultValues: { name: initialName },
  });

  return (
    <CreateDialog
      title={`Rename architecture ${architectureId}`}
      description="Only the display name changes. Modules keep pointing at the same architecture id."
      onClose={onClose}
      errors={errors}
      errorTitle="Could not rename the architecture"
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="rename-architecture-name"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="rename-architecture-name"
          type="text"
          autoFocus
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
                const saved = await onSubmit(input);
                if (saved) {
                  onClose();
                }
              })()
            }
          >
            Save name
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

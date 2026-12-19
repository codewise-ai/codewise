import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import { LAYER_KINDS } from "../../../application/constants/LAYER_KINDS";
import {
  CreateLayerSchema,
  type CreateLayerRequest,
} from "../../../application/model/vms/creation";
import { titleCase } from "../../utils/format";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";

export interface CreateLayerDialogProps {
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CreateLayerRequest) => Promise<boolean>;
}

/** Basic-info dialog for `POST /api/layers`; the layer is refined afterwards. */
export function CreateLayerDialog({
  onClose,
  saving,
  errors,
  onSubmit,
}: CreateLayerDialogProps) {
  const form = useForm<CreateLayerRequest>({
    resolver: zodResolver(CreateLayerSchema),
    mode: "onChange",
    defaultValues: { layerId: "", name: "", kind: "regular" },
  });

  return (
    <CreateDialog
      title="New layer"
      description="Create the layer with its basic info; dependencies and component types are added afterwards."
      onClose={onClose}
      errors={errors}
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="create-layer-id"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Layer ID
        </label>
        <input
          id="create-layer-id"
          type="text"
          {...form.register("layerId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.layerId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.layerId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-layer-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="create-layer-name"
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
          htmlFor="create-layer-kind"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Kind
        </label>
        <select
          id="create-layer-kind"
          {...form.register("kind")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          {LAYER_KINDS.map((kind) => (
            <option key={kind} value={kind}>
              {titleCase(kind)}
            </option>
          ))}
        </select>
        {form.formState.errors.kind ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.kind.message}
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
            Create layer
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

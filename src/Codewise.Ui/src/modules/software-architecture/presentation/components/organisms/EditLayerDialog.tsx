import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import type { LayerDto } from "../../../application/model/dtos/architecture-design";
import { LAYER_KINDS } from "../../../application/constants/LAYER_KINDS";
import {
  EditLayerSchema,
  type UpdateLayerRequest,
} from "../../../application/model/vms/creation";
import { titleCase } from "../../utils/format";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";

export interface EditLayerDialogProps {
  layer: LayerDto;
  siblings: LayerDto[];
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: UpdateLayerRequest) => Promise<boolean>;
}

/** Edits a layer's name, kind and explicit dependencies in one request. */
export function EditLayerDialog({
  layer,
  siblings,
  onClose,
  saving,
  errors,
  onSubmit,
}: EditLayerDialogProps) {
  const form = useForm<UpdateLayerRequest>({
    resolver: zodResolver(EditLayerSchema),
    mode: "onChange",
    defaultValues: {
      name: layer.name,
      kind: layer.kind ?? "regular",
      dependencies: layer.dependencies.map((dependency) => dependency.id),
    },
  });

  const selected = form.watch("dependencies");
  const kind = form.watch("kind");
  const regular = kind === "regular";
  const candidates = siblings.filter((candidate) => candidate.id !== layer.id);

  const toggle = (id: string) => {
    const next = selected.includes(id)
      ? selected.filter((item) => item !== id)
      : [...selected, id];
    form.setValue("dependencies", next, { shouldValidate: true });
  };

  return (
    <CreateDialog
      title={`Edit layer ${layer.id}`}
      description="Rename the layer, change its kind, or pick the layers it may depend on."
      onClose={onClose}
      errors={errors}
      errorTitle="Could not update the layer"
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="edit-layer-name"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="edit-layer-name"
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
          htmlFor="edit-layer-kind"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Kind
        </label>
        <select
          id="edit-layer-kind"
          {...form.register("kind")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          {LAYER_KINDS.map((kind) => (
            <option key={kind} value={kind}>
              {titleCase(kind)}
            </option>
          ))}
        </select>

        <p className="mt-3 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Depends on
        </p>
        {!regular ? (
          <p className="mt-1 text-[10px] text-dim">
            Bottom and Top layers get their dependencies from the architecture rules.
          </p>
        ) : candidates.length === 0 ? (
          <p className="mt-1 text-[10px] text-dim">
            No other layer exists in this architecture.
          </p>
        ) : (
          <div className="mt-1 grid max-h-40 gap-1 overflow-auto rounded-lg border border-line-2 bg-soft/40 p-2">
            {candidates.map((candidate) => (
              <label
                key={candidate.id}
                className="flex items-center gap-2 text-[10.5px] text-ink/80"
              >
                <input
                  type="checkbox"
                  checked={selected.includes(candidate.id)}
                  onChange={() => toggle(candidate.id)}
                  className="size-3.5 accent-[var(--cw-accent)]"
                />
                <span className="font-mono">{candidate.id}</span>
                <span className="text-dim">{candidate.name}</span>
              </label>
            ))}
          </div>
        )}

        <div className="mt-4 flex gap-2">
          <Button
            size="sm"
            loading={saving}
            onClick={() =>
              void form.handleSubmit(async (input) => {
                const saved = await onSubmit({
                  ...input,
                  dependencies: input.kind === "regular" ? input.dependencies : [],
                });
                if (saved) {
                  onClose();
                }
              })()
            }
          >
            Save layer
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

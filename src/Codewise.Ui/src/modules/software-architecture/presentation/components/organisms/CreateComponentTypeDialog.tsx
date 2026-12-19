import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import { COMPONENT_TYPE_KINDS } from "../../../application/constants/ComponentTypeKinds";
import {
  CreateComponentTypeSchema,
  type CreateComponentTypeFormInput,
} from "../../../application/model/vms/creation";
import { titleCase } from "../../utils/format";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";

export interface CreateComponentTypeDialogProps {
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  onSubmit: (input: CreateComponentTypeFormInput) => Promise<boolean>;
}

/**
 * Basic-info dialog for `POST /api/component-types`. The type is finished on the
 * type page with its path template, optional content template, and placeholders.
 */
export function CreateComponentTypeDialog({
  onClose,
  saving,
  errors,
  onSubmit,
}: CreateComponentTypeDialogProps) {
  const form = useForm<CreateComponentTypeFormInput>({
    resolver: zodResolver(CreateComponentTypeSchema),
    mode: "onChange",
    defaultValues: {
      componentTypeId: "",
      name: "",
      kind: "concrete",
      requiresTemplate: false,
    },
  });

  return (
    <CreateDialog
      title="New component type"
      description="Create the type with its basic info. The path template is filled in on the type page; a content template is required only when you ask for it."
      onClose={onClose}
      errors={errors}
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="create-component-type-id"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Component type ID
        </label>
        <input
          id="create-component-type-id"
          type="text"
          {...form.register("componentTypeId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.componentTypeId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.componentTypeId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-component-type-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="create-component-type-name"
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
          htmlFor="create-component-type-kind"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Kind
        </label>
        <select
          id="create-component-type-kind"
          {...form.register("kind")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          {COMPONENT_TYPE_KINDS.map((kind) => (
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

        <label className="mt-3 flex items-start gap-2 rounded-lg bg-soft px-2.5 py-2">
          <input
            type="checkbox"
            {...form.register("requiresTemplate")}
            className="mt-0.5 size-3 accent-[color:var(--cw-accent)]"
          />
          <span className="text-[10px] leading-relaxed text-muted">
            <strong className="block font-semibold text-ink">
              Require content template
            </strong>
            Off by default: the agent writes the source. Turn it on when the
            template must generate the file exactly.
          </span>
        </label>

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
            Create component type
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "@/modules/shared/presentation/components/ui";
import type { ArchitectureCatalogDto } from "../../../application/model/dtos/architecture-design";
import {
  CreateModuleSchema,
  type CreateModuleRequest,
} from "../../../application/model/vms/creation";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";

export interface CreateModuleDialogProps {
  onClose: () => void;
  saving: boolean;
  errors: ApplicationError[] | null;
  architectures: ArchitectureCatalogDto[];
  onSubmit: (input: CreateModuleRequest) => Promise<boolean>;
}

/** Basic-info dialog for `POST /api/modules`; children are added afterwards. */
export function CreateModuleDialog({
  onClose,
  saving,
  errors,
  architectures,
  onSubmit,
}: CreateModuleDialogProps) {
  const form = useForm<CreateModuleRequest>({
    resolver: zodResolver(CreateModuleSchema),
    mode: "onChange",
    defaultValues: {
      moduleId: "",
      name: "",
      architectureId: "",
      rootPath: ".",
    },
  });

  return (
    <CreateDialog
      title="New module"
      description="Create the module with its basic info; layers, boundaries and capability types are added afterwards."
      onClose={onClose}
      errors={errors}
    >
      <form onSubmit={(event) => void event.preventDefault()}>
        <label
          htmlFor="create-module-id"
          className="block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Module ID
        </label>
        <input
          id="create-module-id"
          type="text"
          {...form.register("moduleId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.moduleId ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.moduleId.message}
          </p>
        ) : null}

        <label
          htmlFor="create-module-name"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Name
        </label>
        <input
          id="create-module-name"
          type="text"
          {...form.register("name")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
        <label
          htmlFor="create-module-architecture"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Architecture
        </label>
        <select
          id="create-module-architecture"
          {...form.register("architectureId")}
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 text-[11.5px] text-ink focus:border-brand/60 focus:outline-none"
        >
          <option value="">Own architecture (same id)</option>
          {architectures.map((architecture) => (
            <option key={architecture.id} value={architecture.id}>
              {architecture.name} ({architecture.id})
            </option>
          ))}
        </select>
        <p className="mt-1 text-[9px] text-dim">
          Reuse an existing architecture, or leave empty to create a private one.
        </p>

        <label
          htmlFor="create-module-root"
          className="mt-3 block text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase"
        >
          Root path
        </label>
        <input
          id="create-module-root"
          type="text"
          {...form.register("rootPath")}
          placeholder="."
          className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2.5 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
        />
        <p className="mt-1 text-[9px] text-dim">
          Workspace-relative folder this module&apos;s architecture paths start at; &quot;.&quot; is the workspace root.
        </p>
        {form.formState.errors.rootPath ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.rootPath.message}
          </p>
        ) : null}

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
            Create module
          </Button>
          <Button size="sm" variant="outline" onClick={onClose}>
            Cancel
          </Button>
        </div>
      </form>
    </CreateDialog>
  );
}

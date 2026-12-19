import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { FileText, Pencil } from "lucide-react";
import type { ApplicationError } from "@/common/model/types/error";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import {
  UpdateSpecificationSchema,
  type UpdateSpecificationRequest,
} from "@/modules/shared/application/model/vms/specification";
import { Button } from "../atoms/Button";
import { EmptyState } from "../atoms/EmptyState";
import { ErrorAlert } from "../atoms/ErrorAlert";
import { LoadingPanel } from "../atoms/LoadingSpinner";
import { MarkdownView } from "./MarkdownView";

export interface SpecificationEditorProps {
  document: SpecificationDto | null | undefined;
  loading: boolean;
  errors: ApplicationError[] | null;
  /** Optional retry for the initial read. */
  onRetry?: () => void;
  saving: boolean;
  saveError: ApplicationError[] | null;
  /** Receives the new Markdown content; resolves true when the write succeeded. */
  onSave: (input: UpdateSpecificationRequest) => Promise<boolean>;
}

/**
 * The read/edit surface of one model-item specification. Shared by the layer and
 * component type pages; the store stays outside — everything arrives as props.
 */
export function SpecificationEditor({
  document,
  loading,
  errors,
  onRetry,
  saving,
  saveError,
  onSave,
}: SpecificationEditorProps) {
  const [editing, setEditing] = useState(false);
  const form = useForm<UpdateSpecificationRequest>({
    resolver: zodResolver(UpdateSpecificationSchema),
    mode: "onChange",
    values: { content: document?.content ?? "" },
  });

  if (errors) {
    return (
      <ErrorAlert
        errors={errors}
        title="Could not read the specification"
        onRetry={onRetry}
      />
    );
  }

  if (loading || document === undefined) {
    return (
      <LoadingPanel label="Reading the specification" className="min-h-32" />
    );
  }

  const content = document?.content ?? null;

  if (editing) {
    return (
      <form onSubmit={(event) => void event.preventDefault()}>
        {saveError ? (
          <div className="mb-2">
            <ErrorAlert errors={saveError} title="The change was not saved" />
          </div>
        ) : null}

        <label
          htmlFor="specification-content"
          className="block text-[9.5px] text-dim"
        >
          Specification (Markdown)
        </label>
        <textarea
          id="specification-content"
          rows={14}
          {...form.register("content")}
          className="mt-1 w-full rounded-lg border border-line bg-panel-2 p-3 font-mono text-[10.5px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
        />
        {form.formState.errors.content ? (
          <p className="mt-1 text-[9.5px] text-danger">
            {form.formState.errors.content.message}
          </p>
        ) : null}

        <div className="mt-3 flex gap-2">
          <Button
            size="sm"
            loading={saving}
            onClick={() =>
              void form.handleSubmit(async (input) => {
                const saved = await onSave(input);
                if (saved) {
                  setEditing(false);
                }
              })()
            }
          >
            Save specification
          </Button>
          <Button size="sm" variant="outline" onClick={() => setEditing(false)}>
            Cancel
          </Button>
        </div>
      </form>
    );
  }

  if (!content) {
    return (
      <EmptyState
        icon={<FileText aria-hidden="true" className="size-5" />}
        title="No specification yet"
        description="Write the Markdown specification for this model item; the host stores it as a sidecar file in the workspace."
        className="py-8"
        action={
          <Button size="sm" onClick={() => setEditing(true)}>
            Create specification
          </Button>
        }
      />
    );
  }

  return (
    <div>
      <div className="mb-2 flex justify-end">
        <Button
          size="xs"
          variant="ghost"
          icon={<Pencil aria-hidden="true" className="size-3" />}
          onClick={() => setEditing(true)}
        >
          Edit
        </Button>
      </div>
      {saveError ? (
        <div className="mb-2">
          <ErrorAlert errors={saveError} title="The change was not saved" />
        </div>
      ) : null}
      <MarkdownView content={content} />
    </div>
  );
}

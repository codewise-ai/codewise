import type { ReactNode } from "react";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  CreateDialog,
  ErrorAlert,
  LoadingPanel,
} from "@/modules/shared/presentation/components/ui";
import type { ComponentPreviewDto } from "../../../application/model/dtos/architecture-design";

export interface ComponentPreviewDialogProps {
  componentTypeName: string | null;
  preview: ComponentPreviewDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onClose: () => void;
}

/** Shows the rendered component preview with unforced placeholders highlighted. */
export function ComponentPreviewDialog({
  componentTypeName,
  preview,
  loading,
  errors,
  onClose,
}: ComponentPreviewDialogProps) {
  if (!componentTypeName) {
    return null;
  }

  const previewErrors: ApplicationError[] | null =
    preview && !preview.isValid
      ? preview.errors.map((message) => ({
          subject: "Preview",
          message,
        }))
      : null;

  return (
    <CreateDialog
      title={`${componentTypeName} preview`}
      description="Rendered with the placeholder values this slot forces. Unforced placeholders are marked and must be supplied when the capability is created."
      onClose={onClose}
      errors={errors}
      errorTitle="Could not render the preview"
      panelClassName="max-w-[min(1180px,96vw)]"
    >
      {loading ? (
        <LoadingPanel label="Rendering the component preview" className="min-h-32" />
      ) : null}

      {!loading && previewErrors ? (
        <ErrorAlert errors={previewErrors} title="The preview could not be rendered" />
      ) : null}

      {!loading && preview?.isValid ? (
        <div className="space-y-3">
          {preview.unforcedPlaceholders.length > 0 ? (
            <div className="rounded-xl border border-amber/30 bg-amber/10 p-3">
              <div className="flex flex-wrap items-center gap-2">
                <Badge color="warning" variant="soft">
                  {preview.unforcedPlaceholders.length} unforced
                </Badge>
                <p className="text-[10.5px] font-semibold text-ink">
                  These placeholders need values when the capability is created:
                </p>
              </div>
              <ul className="mt-2 grid gap-1 sm:grid-cols-2">
                {preview.unforcedPlaceholders.map((placeholder) => (
                  <li
                    key={placeholder.id}
                    className="flex items-center gap-2 rounded-lg bg-panel/60 px-2 py-1.5"
                  >
                    <code className="font-mono text-[10px] font-semibold text-amber">
                      «{placeholder.id}»
                    </code>
                    <span className="min-w-0 flex-1 truncate text-[9.5px] text-muted">
                      {placeholder.name} - {placeholder.valueType}
                      {placeholder.many ? "[]" : ""}
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          ) : (
            <div className="rounded-xl border border-line bg-soft px-3 py-2 text-[10px] text-muted">
              Every placeholder of this component type is forced by the slot.
            </div>
          )}

          {preview.unusedPlaceholders.length > 0 ? (
            <div className="rounded-xl border border-line bg-soft px-3 py-2 text-[10px] text-dim">
              The current template does not use:{" "}
              <span className="font-mono text-muted">
                {preview.unusedPlaceholders.join(", ")}
              </span>
            </div>
          ) : null}

          <div>
            <p className="mb-1 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
              Rendered path
            </p>
            <code className="block break-all rounded-lg bg-soft px-2.5 py-2 font-mono text-[10px] text-ink/80">
              {preview.relativePath ?? "(no path rendered)"}
            </code>
          </div>

          <div>
            <p className="mb-1 text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
              Rendered content
            </p>
            <pre className="max-h-[55vh] overflow-auto rounded-xl border border-line bg-canvas p-3 font-mono text-[10.5px] leading-relaxed whitespace-pre-wrap text-ink">
              {highlightMarkers(preview.content ?? "")}
            </pre>
          </div>
        </div>
      ) : null}

      <div className="mt-4 flex justify-end">
        <Button size="sm" variant="outline" onClick={onClose}>
          Close
        </Button>
      </div>
    </CreateDialog>
  );
}

function highlightMarkers(content: string): ReactNode[] {
  return content
    .split(/(«[^»]+»)/g)
    .filter((part) => part.length > 0)
    .map((part, index) =>
      part.startsWith("«") && part.endsWith("»") ? (
        <mark
          key={index}
          className="rounded bg-amber/20 px-0.5 font-semibold text-amber"
        >
          {part}
        </mark>
      ) : (
        <span key={index}>{part}</span>
      ),
    );
}

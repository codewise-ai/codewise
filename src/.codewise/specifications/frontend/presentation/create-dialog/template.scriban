import type { ReactNode } from "react";

import type { ApplicationError } from "@/common/model/types/error";
import { ErrorAlert } from "../atoms/ErrorAlert";

/**
 * The creation modal shell: a centered panel on a dimmed canvas. The dialogs
 * render conditionally, so every open starts with a fresh, empty form.
 */
export function CreateDialog({
  title,
  description,
  onClose,
  errors,
  errorTitle = "Could not create it",
  panelClassName,
  children,
}: {
  title: string;
  description?: string;
  onClose: () => void;
  errors: ApplicationError[] | null;
  errorTitle?: string;
  panelClassName?: string;
  children: ReactNode;
}) {
  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label={title}
      className="fixed inset-0 z-50 grid place-items-center bg-black/60 p-4"
      onClick={onClose}
    >
      <div
        className={`max-h-[92vh] w-full overflow-y-auto rounded-xl border border-line bg-panel p-4 shadow-lg ${panelClassName ?? "max-w-sm"}`}
        onClick={(event) => event.stopPropagation()}
      >
        <h2 className="text-[13px] font-semibold text-ink">{title}</h2>
        {description ? (
          <p className="mt-1 text-[10.5px] leading-relaxed text-muted">
            {description}
          </p>
        ) : null}

        {errors ? (
          <div className="mt-3">
            <ErrorAlert errors={errors} title={errorTitle} />
          </div>
        ) : null}

        <div className="mt-3">{children}</div>
      </div>
    </div>
  );
}

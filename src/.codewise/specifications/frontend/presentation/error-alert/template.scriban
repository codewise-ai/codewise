import { CircleAlert, RotateCw } from "lucide-react";

import type { ApplicationError } from "@/common/model/types/error";
import { Button } from "./Button";

export interface ErrorAlertProps {
  errors: ApplicationError[] | null | undefined;
  title?: string;
  onRetry?: () => void;
  className?: string;
}

export function ErrorAlert({
  errors,
  title = "Something went wrong",
  onRetry,
  className,
}: ErrorAlertProps) {
  if (!errors || errors.length === 0) {
    return null;
  }

  return (
    <div
      role="alert"
      className={`flex flex-wrap items-start gap-3 rounded-xl border border-danger/25 bg-danger/10 p-3.5 ${className ?? ""}`}
    >
      <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-danger" />
      <div className="min-w-0 flex-1">
        <h2 className="text-[12px] font-semibold text-danger">{title}</h2>
        <ul className="mt-1 space-y-0.5 text-[11px] text-muted">
          {errors.map((error, index) => (
            <li key={`${error.subject}-${index}`}>
              <span className="font-medium text-ink">{error.subject}:</span>{" "}
              {error.message}
            </li>
          ))}
        </ul>
      </div>
      {onRetry ? (
        <Button
          size="xs"
          variant="ghost"
          onClick={onRetry}
          icon={<RotateCw aria-hidden="true" className="size-3.5" />}
        >
          Retry
        </Button>
      ) : null}
    </div>
  );
}

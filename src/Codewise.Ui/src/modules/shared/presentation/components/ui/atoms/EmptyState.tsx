import type { ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export interface EmptyStateProps {
  icon?: ReactNode;
  title: string;
  description?: string;
  action?: ReactNode;
  className?: string;
}

export function EmptyState({
  icon,
  title,
  description,
  action,
  className,
}: EmptyStateProps) {
  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed border-line bg-panel px-6 py-12 text-center",
        className,
      )}
    >
      {icon ? (
        <span className="mb-1 grid size-10 place-items-center rounded-xl bg-soft text-dim">
          {icon}
        </span>
      ) : null}
      <h2 className="text-[13px] font-semibold">{title}</h2>
      {description ? (
        <p className="max-w-md text-[11px] text-dim">{description}</p>
      ) : null}
      {action ? <div className="mt-2">{action}</div> : null}
    </div>
  );
}

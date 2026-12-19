import type { ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export interface SectionCardProps {
  title?: string;
  description?: string;
  actions?: ReactNode;
  children: ReactNode;
  className?: string;
  bodyClassName?: string;
}

/** The product panel: a 1px line on the canvas, never a shadowed card. */
export function SectionCard({
  title,
  description,
  actions,
  children,
  className,
  bodyClassName,
}: SectionCardProps) {
  return (
    <section className={cn("rounded-xl border border-line bg-panel", className)}>
      <div className={cn("p-4", bodyClassName)}>
        {title || actions ? (
          <div className="mb-3 flex items-center justify-between gap-3">
            <div className="min-w-0">
              <h2 className="text-[12px] font-semibold text-ink">{title}</h2>
              {description ? (
                <p className="mt-0.5 text-[10.5px] text-dim">{description}</p>
              ) : null}
            </div>
            {actions ? (
              <div className="flex shrink-0 items-center gap-2 text-[10.5px] font-semibold text-brand">
                {actions}
              </div>
            ) : null}
          </div>
        ) : null}
        {children}
      </div>
    </section>
  );
}

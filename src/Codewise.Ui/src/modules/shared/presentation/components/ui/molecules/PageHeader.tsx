import type { ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export interface PageHeaderProps {
  kicker?: string;
  title: string;
  description?: string;
  actions?: ReactNode;
  breadcrumbs?: ReactNode;
  className?: string;
}

export function PageHeader({
  kicker,
  title,
  description,
  actions,
  breadcrumbs,
  className,
}: PageHeaderProps) {
  return (
    <header className={cn("space-y-3", className)}>
      {breadcrumbs ? (
        <div className="flex items-center gap-1.5 text-[10px] text-dim">
          {breadcrumbs}
        </div>
      ) : null}

      <div className="flex flex-wrap items-end justify-between gap-4">
        <div className="min-w-0">
          {kicker ? (
            <p className="text-[10px] font-bold tracking-[1.8px] text-brand uppercase">
              {kicker}
            </p>
          ) : null}
          <h1 className="mt-1 text-[24px] leading-tight font-semibold tracking-[-0.8px] sm:text-[26px]">
            {title}
          </h1>
          {description ? (
            <p className="mt-1 max-w-2xl text-[11.5px] text-dim">{description}</p>
          ) : null}
        </div>
        {actions ? (
          <div className="flex flex-wrap items-center gap-2">{actions}</div>
        ) : null}
      </div>
    </header>
  );
}

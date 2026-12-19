import type { ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export interface StatCardProps {
  label: string;
  value: number | string;
  hint?: string;
  icon?: ReactNode;
  className?: string;
}

export function StatCard({ label, value, hint, icon, className }: StatCardProps) {
  return (
    <div
      className={cn(
        "flex items-start justify-between gap-3 rounded-xl border border-line bg-panel p-4",
        className,
      )}
    >
      <div className="min-w-0">
        <p className="text-[10px] font-semibold tracking-[0.8px] text-dim uppercase">
          {label}
        </p>
        <p className="mt-1 text-[20px] leading-none font-semibold tabular-nums">
          {value}
        </p>
        {hint ? <p className="mt-1 text-[10px] text-dim">{hint}</p> : null}
      </div>
      {icon ? (
        <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-brand-soft text-brand">
          {icon}
        </span>
      ) : null}
    </div>
  );
}

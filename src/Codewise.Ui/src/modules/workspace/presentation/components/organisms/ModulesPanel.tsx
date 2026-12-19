import { ChevronRight } from "lucide-react";
import { Link } from "react-router-dom";

import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import type { ModuleDto } from "@/modules/shared/application/model/dtos/workspace";
import { SectionCard } from "@/modules/shared/presentation/components/ui";
import { cn } from "@/modules/shared/presentation/utils/cn";

export function ModulesPanel({ modules }: { modules: ModuleDto[] }) {
  return (
    <SectionCard
      title="Modules"
      actions={
        <Link to={ROUTES.ARCHITECTURE} className="hover:text-ink">
          View all →
        </Link>
      }
      className="flex flex-col"
      bodyClassName="flex flex-1 flex-col"
    >
      {modules.length === 0 ? (
        <p className="py-6 text-center text-[11px] text-dim">
          No modules are registered yet.
        </p>
      ) : (
        <div className="flex flex-1 flex-col">
          {modules.map((module, index) => (
            <Link
              key={module.id}
              to={ROUTES.ARCHITECTURE}
              className="mb-1.5 flex items-center gap-3 rounded-lg bg-soft px-2.5 py-2.5 transition last:mb-0 hover:bg-soft-2"
            >
              <span className="w-[18px] shrink-0 font-mono text-[10px] text-dim">
                {String(index + 1).padStart(2, "0")}
              </span>

              <span className="min-w-0 flex-1">
                <strong className="block truncate text-[12px] font-semibold">
                  {module.name}
                </strong>
                <small className="mt-0.5 block text-[10px] text-dim">
                  {module.layers} layers · {module.boundaries} boundaries ·{" "}
                  {module.componentTypes} component types
                </small>
              </span>

              <MiniBars
                values={[
                  module.layers,
                  module.boundaries,
                  module.componentTypes,
                  module.components,
                ]}
              />
              <ChevronRight
                aria-hidden="true"
                className="size-3.5 shrink-0 text-dim"
              />
            </Link>
          ))}
        </div>
      )}
    </SectionCard>
  );
}

function MiniBars({ values }: { values: number[] }) {
  const max = Math.max(...values, 1);

  return (
    <span
      aria-hidden="true"
      className="mr-1 flex h-[22px] shrink-0 items-end gap-1"
    >
      {values.map((value, index) => (
        <i
          key={index}
          className={cn(
            "block w-1 rounded-[2px]",
            value > 0 ? "bg-brand/70" : "bg-soft-2",
          )}
          style={{ height: `${Math.max(4, (value / max) * 22)}px` }}
        />
      ))}
    </span>
  );
}

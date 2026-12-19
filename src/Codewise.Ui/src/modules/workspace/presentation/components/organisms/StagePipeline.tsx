import { Fragment } from "react";
import {
  Boxes,
  Braces,
  ChevronRight,
  Workflow,
  type LucideIcon,
} from "lucide-react";
import { Link } from "react-router-dom";

import type { ArchitectureDto } from "@/modules/shared/application/model/dtos/workspace";
import { cn } from "@/modules/shared/presentation/utils/cn";
import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";

interface StageCount {
  value: number;
  label: string;
}

interface Stage {
  id: string;
  number: string;
  title: string;
  description: string;
  to: string;
  icon: LucideIcon;
  tone: "brand" | "violet";
  counts: StageCount[];
}

export function StagePipeline({ summary }: { summary: ArchitectureDto }) {
  const totals = summary.totals;

  const stages: Stage[] = [
    {
      id: "system",
      number: "01",
      title: "System Design",
      description: "Modules that form the system and the boundaries they implement.",
      to: ROUTES.SOFTWARE,
      icon: Boxes,
      tone: "violet",
      counts: [
        { value: totals.modules, label: "Modules" },
        { value: totals.boundaries, label: "Boundaries" },
      ],
    },
    {
      id: "architecture",
      number: "02",
      title: "Architecture",
      description: "Standalone architectures that define module structure.",
      to: ROUTES.ARCHITECTURE,
      icon: Workflow,
      tone: "brand",
      counts: [
        { value: totals.componentTypes, label: "Types" },
        { value: totals.capabilityTypes, label: "Cap. types" },
      ],
    },
    {
      id: "development",
      number: "03",
      title: "Development",
      description: "Components and capabilities.",
      to: ROUTES.DEVELOPMENT,
      icon: Braces,
      tone: "brand",
      counts: [
        { value: totals.components, label: "Components" },
        { value: totals.capabilities, label: "Capabilities" },
      ],
    },
  ];

  return (
    <>
      {/* Desktop pipeline */}
      <div className="hidden items-stretch gap-2 md:flex">
        {stages.map((stage, index) => {
          const Icon = stage.icon;

          return (
            <Fragment key={stage.id}>
              <Link
                to={stage.to}
                className="group flex flex-1 flex-col rounded-xl border border-line bg-panel p-4 transition hover:border-brand/30"
                style={{
                  backgroundImage:
                    "linear-gradient(180deg, var(--cw-soft), transparent)",
                }}
              >
                <div className="mb-3 flex items-center justify-between">
                  <span className="font-mono text-[10px] tracking-[0.5px] text-dim">
                    {stage.number}
                  </span>
                  <span
                    className={cn(
                      "grid size-[26px] place-items-center rounded-lg",
                      stage.tone === "violet"
                        ? "bg-violet/10 text-violet"
                        : "bg-brand-soft text-brand",
                    )}
                  >
                    <Icon aria-hidden="true" className="size-[13px]" />
                  </span>
                </div>

                <h3 className="text-[14px] font-semibold">{stage.title}</h3>
                <p className="mt-1 text-[11px] leading-relaxed text-dim">
                  {stage.description}
                </p>

                <div className="mt-auto flex flex-wrap gap-x-4 gap-y-2 pt-3">
                  {stage.counts.map((count) => (
                    <span key={count.label} className="block">
                      <b className="block text-[16px] leading-none font-semibold tabular-nums">
                        {count.value.toLocaleString("en-US")}
                      </b>
                      <span className="text-[10px] text-dim">{count.label}</span>
                    </span>
                  ))}
                </div>

                <div className="mt-3 border-t border-line-2 pt-2.5 text-[10.5px] font-semibold text-brand">
                  Open stage →
                </div>
              </Link>

              {index < stages.length - 1 ? (
                <span className="grid w-4 place-items-center text-line">
                  <ChevronRight aria-hidden="true" className="size-3.5" />
                </span>
              ) : null}
            </Fragment>
          );
        })}
      </div>

      {/* Mobile timeline */}
      <div className="rounded-xl border border-line bg-panel p-3 md:hidden">
        <div className="relative">
          <div className="absolute top-3 bottom-3 left-[11px] w-px bg-line" />

          {stages.map((stage) => {
            const Icon = stage.icon;
            const meta = stage.counts
              .map((count) => `${count.value.toLocaleString("en-US")} ${count.label}`)
              .join(" · ");

            return (
              <Link
                key={stage.id}
                to={stage.to}
                className="relative flex items-center gap-3 py-3"
              >
                <span className="z-10 grid size-[23px] shrink-0 place-items-center rounded-full border border-line bg-panel text-dim">
                  <Icon aria-hidden="true" className="size-[11px]" />
                </span>

                <span className="min-w-0 flex-1">
                  <span className="block text-[12.5px] font-semibold">
                    {stage.title}
                  </span>
                  <span className="mt-0.5 block text-[9.5px] text-dim">
                    {meta}
                  </span>
                </span>

                <ChevronRight aria-hidden="true" className="size-3.5 text-dim" />
              </Link>
            );
          })}
        </div>
      </div>
    </>
  );
}

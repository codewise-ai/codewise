import { ArrowLeft, Clock3 } from "lucide-react";
import { Link } from "react-router-dom";

import {
  Badge,
  PageHeader,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import { ROUTES } from "../../constants/ROUTES";

export interface StagePlaceholderPageProps {
  kicker: string;
  title: string;
  description: string;
  phase: number;
  items: string[];
}

export function StagePlaceholderPage({
  kicker,
  title,
  description,
  phase,
  items,
}: StagePlaceholderPageProps) {
  return (
    <div className="space-y-5">
      <PageHeader
        kicker={kicker}
        title={title}
        description={description}
        breadcrumbs={
          <>
            <Link to={ROUTES.OVERVIEW} className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <span className="text-ink">{title}</span>
          </>
        }
        actions={
          <Badge color="primary" variant="outline">
            Phase {phase}
          </Badge>
        }
      />

      <SectionCard
        title="Planned for this phase"
        actions={
          <span className="inline-flex items-center gap-1.5 text-dim">
            <Clock3 aria-hidden="true" className="size-3.5" />
            Not built yet
          </span>
        }
      >
        <p className="text-[11.5px] leading-relaxed text-muted">
          The shell, the data ports and the design tokens are ready. This stage
          gets its own screens in phase {phase}, keeping the same layer and
          component-type rules.
        </p>

        <ul className="mt-3 grid gap-2 sm:grid-cols-2">
          {items.map((item) => (
            <li
              key={item}
              className="rounded-lg border border-line bg-soft px-3 py-2 text-[11px] text-muted"
            >
              {item}
            </li>
          ))}
        </ul>

        <Link
          to={ROUTES.OVERVIEW}
          className="mt-4 inline-flex h-8 items-center gap-1.5 rounded-lg border border-line px-2.5 text-[11px] font-semibold text-muted transition hover:border-brand/40 hover:text-ink"
        >
          <ArrowLeft aria-hidden="true" className="size-3.5" />
          Back to overview
        </Link>
      </SectionCard>
    </div>
  );
}

import { Link } from "react-router-dom";

import { ROUTES } from "@/modules/shared/presentation/constants/ROUTES";
import type { CoverageDto } from "@/modules/shared/application/model/dtos/workspace";
import { SectionCard } from "@/modules/shared/presentation/components/ui";

export function WorkspacePanel({
  coverage,
}: {
  coverage: CoverageDto | null;
}) {
  const percent = coverage?.percent ?? 0;
  const controlled = coverage?.controlledFiles ?? 0;
  const total = coverage?.totalFiles ?? 0;

  return (
    <SectionCard
      title="Workspace coverage"
      actions={
        <Link to={ROUTES.WORKSPACE.ROOT} className="hover:text-ink">
          Open →
        </Link>
      }
    >
      <div className="flex items-baseline justify-between gap-3">
        <b className="text-[20px] leading-none font-semibold tabular-nums">
          {coverage ? `${percent}%` : "—"}
        </b>
        <span className="text-[9.5px] text-dim">
          {coverage
            ? `${controlled.toLocaleString("en-US")} of ${total.toLocaleString("en-US")} files covered`
            : "Coverage unavailable"}
        </span>
      </div>

      <div
        role="progressbar"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={percent}
        aria-label="Source file coverage"
        className="mt-2 h-[5px] overflow-hidden rounded-full bg-soft-2"
      >
        <div
          className="h-full rounded-full bg-brand transition-[width]"
          style={{ width: `${percent}%` }}
        />
      </div>

      <div className="mt-3 flex gap-4 border-t border-line-2 pt-2.5 text-[10.5px] font-semibold text-brand">
        <Link to={ROUTES.WORKSPACE.FILES} className="hover:text-ink">
          Source files →
        </Link>
        <Link to={ROUTES.ASSETS} className="hover:text-ink">
          Assets →
        </Link>
      </div>
    </SectionCard>
  );
}

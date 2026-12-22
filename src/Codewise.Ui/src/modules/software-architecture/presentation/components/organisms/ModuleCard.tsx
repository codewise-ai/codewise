import { ChevronRight } from "lucide-react";
import { Link } from "react-router-dom";

import { Badge } from "@/modules/shared/presentation/components/ui";
import type { ModuleDto } from "../../../application/model/dtos/architecture-design";
import {
  layerStatistics,
  moduleStatistics,
} from "../../../application/services/architecture-statistics";
import {
  layerHref,
  layerSubtitle,
  moduleHref,
} from "../../utils/format";

export function ModuleCard({ module }: { module: ModuleDto }) {
  const stats = moduleStatistics(module);
  const visibleLayers = module.layers.slice(0, 4);

  return (
    <article className="flex flex-col rounded-xl border border-line bg-panel p-4">
      <div className="mb-3 flex items-start justify-between gap-2">
        <div className="min-w-0">
          <h3 className="truncate text-[13px] font-semibold">{module.name}</h3>
          <p className="mt-0.5 font-mono text-[9px] text-dim">
            root {module.rootPath} · {stats.layers} layers · {stats.boundaries} boundaries ·{" "}
            {stats.capabilityTypes} capability types
          </p>
        </div>
        <Badge color="secondary" variant="soft">
          Module
        </Badge>
      </div>

      <div className="space-y-1">
        {visibleLayers.length === 0 ? (
          <p className="rounded-lg bg-soft px-2 py-3 text-center text-[10px] text-dim">
            No layers yet.
          </p>
        ) : (
          visibleLayers.map((layer, index) => {
            const layerStats = layerStatistics(layer);

            return (
              <Link
                key={layer.id}
                to={layerHref(module.id, layer.id)}
                className="flex items-center gap-2 rounded-lg bg-soft px-2 py-1.5 transition hover:bg-soft-2"
              >
                <span className="w-4 shrink-0 font-mono text-[8px] text-dim">
                  {String(index + 1).padStart(2, "0")}
                </span>
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-[10.5px] font-medium">
                    {layer.name}
                  </span>
                  <span className="mt-0.5 block truncate text-[9px] text-dim">
                    {layerSubtitle(layer)}
                  </span>
                </span>
                <em className="shrink-0 font-mono text-[9px] font-normal text-dim not-italic">
                  {layerStats.componentTypes} types
                </em>
                <ChevronRight
                  aria-hidden="true"
                  className="size-3 shrink-0 text-dim"
                />
              </Link>
            );
          })
        )}

        {module.layers.length > visibleLayers.length ? (
          <p className="px-2 pt-1 text-[9px] text-dim">
            +{module.layers.length - visibleLayers.length} more layers
          </p>
        ) : null}
      </div>

      <div className="mt-3 flex items-center justify-between gap-2 border-t border-line-2 pt-2.5">
        <Link
          to={moduleHref(module.id)}
          className="text-[10.5px] font-semibold text-brand hover:text-ink"
        >
          Open module →
        </Link>
        <em className="font-mono text-[9px] font-normal text-dim not-italic">
          {stats.componentTypes} component types
        </em>
      </div>
    </article>
  );
}

import { Fragment, useEffect, useMemo, useState } from "react";
import { ChevronDown, ChevronRight, Lock } from "lucide-react";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  ErrorAlert,
} from "@/modules/shared/presentation/components/ui";
import { cn } from "@/modules/shared/presentation/utils/cn";
import type {
  BoundaryBindingDto,
  BoundaryDto,
  UpdateBoundaryBindingRequest,
} from "../../../application/model/dtos/architecture-design";

const RESERVED_BOUNDARY_IDS = new Set(["shared", "composition"]);

export function isReservedBoundary(boundaryId: string): boolean {
  return RESERVED_BOUNDARY_IDS.has(boundaryId);
}

interface TreeNode {
  boundary: BoundaryDto;
  children: TreeNode[];
}

function compareBoundaries(left: BoundaryDto, right: BoundaryDto): number {
  const reservedDelta =
    Number(isReservedBoundary(left.id)) - Number(isReservedBoundary(right.id));
  return reservedDelta !== 0
    ? reservedDelta
    : left.name.localeCompare(right.name);
}

/** Builds the catalog hierarchy from `parentBoundaryId`; orphans become roots. */
function buildForest(boundaries: BoundaryDto[]): TreeNode[] {
  const ids = new Set(boundaries.map((boundary) => boundary.id));
  const childrenOf = new Map<string, BoundaryDto[]>();
  const roots: BoundaryDto[] = [];

  for (const boundary of boundaries) {
    const parentId =
      boundary.parentBoundaryId && ids.has(boundary.parentBoundaryId)
        ? boundary.parentBoundaryId
        : null;
    if (parentId) {
      const siblings = childrenOf.get(parentId) ?? [];
      siblings.push(boundary);
      childrenOf.set(parentId, siblings);
    } else {
      roots.push(boundary);
    }
  }

  const toNode = (boundary: BoundaryDto): TreeNode => ({
    boundary,
    children: (childrenOf.get(boundary.id) ?? [])
      .slice()
      .sort(compareBoundaries)
      .map(toNode),
  });

  return roots.slice().sort(compareBoundaries).map(toNode);
}

export interface BoundaryBindingPanelProps {
  boundaries: BoundaryBindingDto[];
  catalogBoundaries: BoundaryDto[];
  error: ApplicationError[] | null;
  onBind: (input: {
    bindingId: string;
    name: string;
    targetBoundaryId: string;
  }) => Promise<boolean>;
  onUpdate: (
    bindingId: string,
    input: UpdateBoundaryBindingRequest,
  ) => Promise<boolean>;
  onUnbind: (bindingId: string) => Promise<boolean>;
}

/**
 * The module's boundary management: a catalog tree with a per-boundary editor. Selecting a
 * boundary binds it to the current module or edits the existing binding, including its
 * module-local id. Shared and Composition are implicit in every module and can only be
 * renamed locally.
 */
export function BoundaryBindingPanel({
  boundaries,
  catalogBoundaries,
  error,
  onBind,
  onUpdate,
  onUnbind,
}: BoundaryBindingPanelProps) {
  const forest = useMemo(
    () => buildForest(catalogBoundaries),
    [catalogBoundaries],
  );
  const bindingByTarget = useMemo(
    () =>
      new Map(
        boundaries.map((binding) => [binding.targetBoundaryId, binding]),
      ),
    [boundaries],
  );

  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [expanded, setExpanded] = useState<Set<string>>(
    () => new Set(catalogBoundaries.map((boundary) => boundary.id)),
  );
  const [formId, setFormId] = useState("");
  const [formName, setFormName] = useState("");
  const [saving, setSaving] = useState(false);

  const selected =
    catalogBoundaries.find((boundary) => boundary.id === selectedId) ?? null;
  const binding = selectedId ? bindingByTarget.get(selectedId) ?? null : null;
  const reserved = selected ? isReservedBoundary(selected.id) : false;

  useEffect(() => {
    if (!selected) {
      setFormId("");
      setFormName("");
      return;
    }

    setFormId(binding?.id ?? selected.id);
    setFormName(binding?.name ?? selected.name);
  }, [selected, binding]);

  const toggleExpanded = (boundaryId: string) => {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(boundaryId)) {
        next.delete(boundaryId);
      } else {
        next.add(boundaryId);
      }
      return next;
    });
  };

  const save = async () => {
    if (!selected) {
      return;
    }

    const bindingId = formId.trim();
    const name = formName.trim();
    if (!bindingId || !name) {
      return;
    }

    setSaving(true);
    try {
      if (binding) {
        await onUpdate(binding.id, {
          newBindingId: bindingId,
          name,
          targetBoundaryId: selected.id,
        });
      } else {
        await onBind({ bindingId, name, targetBoundaryId: selected.id });
      }
    } finally {
      setSaving(false);
    }
  };

  const unbind = async () => {
    if (!binding) {
      return;
    }

    setSaving(true);
    try {
      await onUnbind(binding.id);
    } finally {
      setSaving(false);
    }
  };

  const renderNodes = (nodes: TreeNode[], depth: number) =>
    nodes.map((node) => {
      const item = node.boundary;
      const itemBinding = bindingByTarget.get(item.id) ?? null;
      const itemReserved = isReservedBoundary(item.id);
      const isSelected = item.id === selectedId;
      const isExpanded = expanded.has(item.id);

      return (
        <Fragment key={item.id}>
          <div
            className={cn(
              "flex items-center gap-1 rounded-lg pr-2 transition",
              isSelected ? "bg-brand-soft" : "hover:bg-soft-2",
            )}
            style={{ paddingLeft: `${8 + depth * 14}px` }}
          >
            {node.children.length > 0 ? (
              <button
                type="button"
                aria-label={
                  isExpanded
                    ? `Collapse ${item.name}`
                    : `Expand ${item.name}`
                }
                aria-expanded={isExpanded}
                onClick={() => toggleExpanded(item.id)}
                className="grid size-5 shrink-0 place-items-center text-dim hover:text-ink"
              >
                {isExpanded ? (
                  <ChevronDown aria-hidden="true" className="size-3" />
                ) : (
                  <ChevronRight aria-hidden="true" className="size-3" />
                )}
              </button>
            ) : (
              <span aria-hidden="true" className="size-5 shrink-0" />
            )}

            <button
              type="button"
              aria-pressed={isSelected}
              onClick={() => setSelectedId(item.id)}
              className="flex min-w-0 flex-1 items-center gap-2 py-1.5 text-left"
            >
              <span
                className={cn(
                  "grid size-4 shrink-0 place-items-center rounded-md",
                  itemReserved
                    ? "bg-amber/10 text-amber"
                    : itemBinding
                      ? "bg-brand-soft text-brand"
                      : "bg-soft-2 text-dim",
                )}
              >
                {itemReserved ? (
                  <Lock aria-hidden="true" className="size-2.5" />
                ) : (
                  <span className="size-1.5 rounded-full bg-current" />
                )}
              </span>
              <span className="min-w-0 flex-1">
                <strong
                  className={cn(
                    "block truncate text-[10.5px] font-semibold",
                    itemReserved ? "text-muted" : "text-ink",
                  )}
                >
                  {item.name}
                </strong>
                <small className="mt-0.5 block truncate font-mono text-[8.5px] text-dim">
                  {itemBinding ? itemBinding.id : item.id}
                </small>
              </span>
              {itemReserved ? (
                <Badge color="warning" variant="soft" size="xs">
                  implicit
                </Badge>
              ) : itemBinding ? (
                <Badge color="success" variant="soft" size="xs">
                  bound
                </Badge>
              ) : null}
            </button>
          </div>
          {node.children.length > 0 && isExpanded
            ? renderNodes(node.children, depth + 1)
            : null}
        </Fragment>
      );
    });

  return (
    <div className="grid gap-3">
      <div className="grid gap-3 md:grid-cols-2">
        <div className="rounded-lg border border-line bg-panel-2 p-1.5">
          <div className="flex items-center justify-between px-1.5 py-1 text-[9px] text-dim">
            <span>Workspace boundaries</span>
            <span>
              {boundaries.length} bound · {catalogBoundaries.length} total
            </span>
          </div>
          <div className="max-h-96 overflow-auto">
            {forest.length === 0 ? (
              <p className="py-3 text-center text-[10px] text-dim">
                The boundary catalog is empty.
              </p>
            ) : (
              renderNodes(forest, 0)
            )}
          </div>
        </div>

        <div className="rounded-lg border border-line bg-panel-2 p-2.5">
          {!selected ? (
            <p className="py-6 text-center text-[10.5px] text-dim">
              Select a boundary to bind it to this module or edit its binding.
            </p>
          ) : (
            <form
              className="grid gap-2"
              onSubmit={(event) => {
                event.preventDefault();
                void save();
              }}
            >
              <div className="flex items-center justify-between gap-2">
                <strong className="min-w-0 truncate text-[11px] font-semibold text-ink">
                  {selected.name}
                </strong>
                {reserved ? (
                  <Badge color="warning" variant="outline" size="xs">
                    implicit in every module
                  </Badge>
                ) : binding ? (
                  <Badge color="success" variant="outline" size="xs">
                    bound
                  </Badge>
                ) : (
                  <Badge color="neutral" variant="outline" size="xs">
                    not bound
                  </Badge>
                )}
              </div>
              <small className="block font-mono text-[8.5px] text-dim">
                target: {selected.id}
              </small>

              <label className="grid gap-1">
                <span className="text-[9px] font-semibold text-dim">
                  Binding id
                </span>
                <input
                  aria-label="Binding id"
                  value={formId}
                  onChange={(event) => setFormId(event.target.value)}
                  className="h-8 rounded-lg border border-line bg-panel px-2 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
                />
              </label>
              <label className="grid gap-1">
                <span className="text-[9px] font-semibold text-dim">
                  Binding name
                </span>
                <input
                  aria-label="Binding name"
                  value={formName}
                  onChange={(event) => setFormName(event.target.value)}
                  className="h-8 rounded-lg border border-line bg-panel px-2 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
                />
              </label>

              {reserved ? (
                <p className="text-[8.5px] leading-relaxed text-dim">
                  This boundary is implicit in every module. Its local id and
                  name can change; it cannot be unbound or retargeted.
                </p>
              ) : null}

              <div className="mt-1 flex flex-wrap items-center gap-2">
                <Button
                  type="submit"
                  size="sm"
                  loading={saving}
                  disabled={!formId.trim() || !formName.trim()}
                >
                  {binding ? "Save binding" : "Bind"}
                </Button>
                {binding && !reserved ? (
                  <Button
                    type="button"
                    size="sm"
                    variant="ghost"
                    disabled={saving}
                    onClick={() => void unbind()}
                  >
                    Unbind
                  </Button>
                ) : null}
              </div>
            </form>
          )}
        </div>
      </div>

      {error ? (
        <ErrorAlert errors={error} title="Could not change the binding" />
      ) : null}
    </div>
  );
}

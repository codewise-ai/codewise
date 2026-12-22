import { useEffect, useMemo, useRef, useState, type CSSProperties } from "react";
import {
  ArrowLeft,
  ChevronDown,
  Copy,
  File,
  Folder,
  GitBranch,
  Search,
} from "lucide-react";
import { Link } from "react-router-dom";

import { Button } from "@/modules/shared/presentation/components/ui";
import { cn } from "@/modules/shared/presentation/utils/cn";
import type { ArchitectureCatalogDto } from "../../../application/model/dtos/architecture-design";
import {
  buildComponentTypeTree,
  collectDirectoryKeys,
  type PathToken,
  type PathTokenKind,
  type TreeFileNode,
  type TreeNode,
} from "../../utils/component-type-tree";
import { componentTypeHref } from "../../utils/format";

const KNOWN_LAYER_IDS = new Set([
  "model",
  "application",
  "infrastructure",
  "cli",
  "common",
  "presentation",
  "wiring",
]);

const TOKEN_CLASS: Record<Exclude<PathTokenKind, "text">, string> = {
  boundary:
    "rounded border border-dashed border-amber/40 bg-amber/10 px-[3px] font-mono text-[0.93em] leading-[1.45] whitespace-nowrap text-amber",
  component:
    "rounded border border-dashed border-violet/40 bg-violet/10 px-[3px] font-mono text-[0.93em] leading-[1.45] whitespace-nowrap text-violet",
  placeholder:
    "rounded border border-dashed border-[rgba(143,211,208,0.35)] bg-[rgba(143,211,208,0.08)] px-[3px] font-mono text-[0.93em] leading-[1.45] whitespace-nowrap text-[var(--cw-layer-common)]",
};

const STANDARD_TOKEN_CLASS =
  "rounded bg-brand-soft px-[3px] font-mono text-[0.93em] leading-[1.45] whitespace-nowrap text-brand";

function layerColor(layerId: string): string {
  return KNOWN_LAYER_IDS.has(layerId)
    ? `var(--cw-layer-${layerId})`
    : "var(--cw-dim)";
}

function layerColorMix(layerId: string, percent: number): string {
  return `color-mix(in oklab, ${layerColor(layerId)} ${percent}%, transparent)`;
}

function LayerPill({ layerId }: { layerId: string }) {
  const style: CSSProperties = {
    color: layerColor(layerId),
    backgroundColor: layerColorMix(layerId, 12),
    borderColor: layerColorMix(layerId, 26),
  };

  return (
    <span
      style={style}
      className="inline-flex items-center rounded border px-1 py-px font-sans text-[7.5px] leading-[1.35] font-bold tracking-[0.03em] whitespace-nowrap uppercase"
    >
      {layerId}
    </span>
  );
}

function PathTokens({ tokens }: { tokens: PathToken[] }) {
  return (
    <>
      {tokens.map((token, index) =>
        token.kind === "text" ? (
          <span key={index}>{token.text}</span>
        ) : (
          <span key={index} className={TOKEN_CLASS[token.kind]}>
            {token.text}
          </span>
        ),
      )}
    </>
  );
}

interface TreeRenderContext {
  architectureId: string;
  collapsed: Set<string>;
  copiedPath: string | null;
  onToggleDir: (key: string) => void;
  onCopy: (path: string) => void;
}

function FileRow({
  node,
  context,
}: {
  node: TreeFileNode;
  context: TreeRenderContext;
}) {
  const copied = context.copiedPath === node.path;

  return (
    <div
      title={node.path}
      className="group grid grid-cols-[16px_14px_auto_minmax(0,1fr)_22px] items-center gap-1.5 rounded-[7px] px-1.5 py-1 transition hover:bg-soft"
    >
      <span aria-hidden="true" className="size-4" />
      <File aria-hidden="true" className="size-3.5 shrink-0 text-dim" />
      <span className="min-w-0 font-mono text-[10.5px] leading-normal break-words text-ink">
        <PathTokens tokens={node.tokens} />
      </span>
      <span className="flex min-w-0 flex-wrap items-center gap-1">
        {node.entries.map((entry) => (
          <Link
            key={`${entry.layerId}:${entry.id}`}
            to={componentTypeHref(context.architectureId, entry.layerId, entry.id)}
            title={`${entry.name} — open component type`}
            className="inline-flex items-center gap-1 rounded-[7px] border border-line-2 bg-panel/80 px-1.5 py-0.5 font-mono text-[8.5px] text-ink transition hover:border-brand/40 hover:bg-brand-soft hover:text-brand"
          >
            <LayerPill layerId={entry.layerId} />
            <code className="font-mono text-[8.5px] whitespace-nowrap text-current">
              {entry.id}
            </code>
          </Link>
        ))}
      </span>
      <button
        type="button"
        onClick={() => context.onCopy(node.path)}
        title="Copy workspace-relative path"
        aria-label={`Copy path ${node.path}`}
        className={cn(
          "relative grid size-[22px] place-items-center rounded-md text-dim opacity-0 transition group-hover:opacity-100 hover:bg-soft-2 hover:text-ink focus-visible:opacity-100",
          copied && "text-brand opacity-100",
        )}
      >
        <Copy aria-hidden="true" className="size-3" />
        {copied ? (
          <span className="absolute right-0 bottom-6 z-[3] rounded-[5px] border border-line bg-panel-2 px-1.5 py-0.5 font-sans text-[8px] font-medium whitespace-nowrap text-ink">
            copied
          </span>
        ) : null}
      </button>
    </div>
  );
}

function TreeNodeView({
  node,
  context,
}: {
  node: TreeNode;
  context: TreeRenderContext;
}) {
  if (node.kind === "file") {
    return <FileRow node={node} context={context} />;
  }

  const collapsed = context.collapsed.has(node.key);

  return (
    <div>
      <button
        type="button"
        onClick={() => context.onToggleDir(node.key)}
        aria-expanded={!collapsed}
        className="flex min-h-[27px] w-full cursor-pointer items-center gap-1.5 rounded-[7px] px-1.5 py-1 text-left transition hover:bg-soft"
      >
        <span className="grid size-4 shrink-0 place-items-center rounded text-dim">
          <ChevronDown
            aria-hidden="true"
            className={cn(
              "size-3 transition-transform",
              collapsed && "-rotate-90",
            )}
          />
        </span>
        <Folder aria-hidden="true" className="size-3.5 shrink-0 text-amber/70" />
        <span className="min-w-0 font-mono text-[10.5px] leading-normal break-words text-ink/85">
          <PathTokens tokens={node.tokens} />
        </span>
        {node.boundary ? (
          <span className="inline-flex shrink-0 items-center gap-1 rounded-full border border-brand/25 bg-brand-soft px-1.5 py-px text-[8px] font-semibold whitespace-nowrap text-brand">
            <span aria-hidden="true" className="size-1 rounded-full bg-brand" />
            {node.boundary} · standard boundary
          </span>
        ) : null}
        <span className="ml-auto shrink-0 pl-2 font-mono text-[8.5px] text-dim">
          {node.count}
        </span>
      </button>
      {collapsed ? null : (
        <div className="ml-[11px] border-l border-line pl-[9px]">
          {node.children.map((child) => (
            <TreeNodeView key={child.key} node={child} context={context} />
          ))}
        </div>
      )}
    </div>
  );
}

async function copyToClipboard(text: string): Promise<boolean> {
  if (navigator.clipboard?.writeText) {
    try {
      await navigator.clipboard.writeText(text);
      return true;
    } catch {
      // Fall through to the legacy path when the clipboard API is unavailable.
    }
  }

  const area = document.createElement("textarea");
  area.value = text;
  area.style.position = "fixed";
  area.style.opacity = "0";
  document.body.appendChild(area);
  area.select();

  let copied = false;
  try {
    copied = document.execCommand("copy");
  } catch {
    copied = false;
  }
  document.body.removeChild(area);
  return copied;
}

export interface ComponentTypeTreeProps {
  architectureId: string;
  layers: ArchitectureCatalogDto["layers"];
  onBack: () => void;
}

/**
 * The architecture page's component type tree: every component type placed at its
 * workspace-relative path template. Non-standard boundaries stay `{boundary}` paths;
 * literal `shared` and composition (`wiring`) folders keep their real addresses. Each
 * type chip opens that component type's page.
 */
export function ComponentTypeTree({
  architectureId,
  layers,
  onBack,
}: ComponentTypeTreeProps) {
  const [filter, setFilter] = useState("");
  const [collapsed, setCollapsed] = useState<Set<string>>(() => new Set());
  const [copiedPath, setCopiedPath] = useState<string | null>(null);
  const copyTimer = useRef<number | null>(null);

  useEffect(() => {
    setFilter("");
    setCollapsed(new Set());
    setCopiedPath(null);
  }, [architectureId]);

  useEffect(
    () => () => {
      if (copyTimer.current !== null) {
        window.clearTimeout(copyTimer.current);
      }
    },
    [],
  );

  const model = useMemo(
    () => buildComponentTypeTree(layers, filter),
    [layers, filter],
  );

  const handleFilterChange = (value: string) => {
    setFilter(value);
    setCollapsed(new Set());
  };

  const handleToggleDir = (key: string) => {
    setCollapsed((current) => {
      const next = new Set(current);
      if (next.has(key)) {
        next.delete(key);
      } else {
        next.add(key);
      }
      return next;
    });
  };

  const handleExpandAll = () => {
    setCollapsed(new Set());
  };

  const handleCollapseAll = () => {
    setCollapsed(new Set(collectDirectoryKeys(model.nodes)));
  };

  const handleCopy = (path: string) => {
    void copyToClipboard(path).then((copied) => {
      if (!copied) {
        return;
      }
      setCopiedPath(path);
      if (copyTimer.current !== null) {
        window.clearTimeout(copyTimer.current);
      }
      copyTimer.current = window.setTimeout(() => {
        setCopiedPath(null);
        copyTimer.current = null;
      }, 1300);
    });
  };

  const context: TreeRenderContext = {
    architectureId,
    collapsed,
    copiedPath,
    onToggleDir: handleToggleDir,
    onCopy: handleCopy,
  };

  const summary = model.filtered
    ? `${model.matchedTypes} of ${model.totalTypes} component types`
    : `${model.totalTypes} component types · ${model.layersCount} layers`;

  return (
    <div className="bg-panel">
      <header className="flex flex-wrap items-center justify-between gap-3 border-b border-line-2 bg-gradient-to-b from-white/[0.022] to-transparent px-4 py-3">
        <div className="flex min-w-0 items-center gap-2">
          <h2 className="flex items-center gap-2 text-[13.5px] font-semibold tracking-[-0.01em] text-ink">
            <GitBranch aria-hidden="true" className="size-4 shrink-0 text-brand" />
            Component type tree
          </h2>
          <span className="rounded-full bg-soft-2 px-1.5 py-px font-mono text-[9px] text-muted">
            {model.filtered
              ? `${model.matchedTypes} / ${model.totalTypes}`
              : model.totalTypes}
          </span>
        </div>
        <div className="flex flex-wrap items-center justify-end gap-2">
          <span className="inline-flex shrink-0 items-center gap-1.5 rounded-lg border border-line bg-canvas/60 px-2 py-1.5 font-mono text-[9.5px] text-muted">
            <Folder aria-hidden="true" className="size-3 shrink-0 text-amber" />
            workspace root <code className="font-mono text-[9.5px] text-brand">./</code>
          </span>
          <Button
            size="sm"
            variant="ghost"
            icon={<ArrowLeft aria-hidden="true" className="size-3.5" />}
            onClick={onBack}
            className="h-[30px] rounded-lg border border-line bg-canvas/60 px-2.5 text-[10.5px]"
          >
            Layers
          </Button>
        </div>
      </header>

      <div className="border-b border-line-2 px-4 py-2.5 text-[10.5px] leading-[1.7] text-muted">
        <p className="max-w-[820px]">
          Every component type placed at its address relative to the workspace root.
          Non-standard boundaries stay as{" "}
          <code className={TOKEN_CLASS.boundary}>{"{boundary}"}</code>. Paths whose
          template names a standard boundary —{" "}
          <code className={STANDARD_TOKEN_CLASS}>shared</code> or{" "}
          <code className={STANDARD_TOKEN_CLASS}>composition</code> — keep their real
          workspace path and get a standard-boundary badge. Each file carries its layer
          label; module and capability labels are omitted.
        </p>
      </div>

      <div className="flex flex-wrap items-end gap-3 border-b border-line-2 px-4 py-2.5">
        <label className="flex min-w-0 max-w-[360px] flex-1 basis-[220px] flex-col gap-1.5">
          <span className="text-[8px] font-bold tracking-[0.14em] text-dim uppercase">
            Filter
          </span>
          <span className="flex h-[30px] w-full items-center gap-1.5 rounded-lg border border-line bg-canvas/60 px-2.5 focus-within:border-brand/40">
            <Search aria-hidden="true" className="size-3 shrink-0 text-dim" />
            <input
              type="search"
              value={filter}
              onChange={(event) => handleFilterChange(event.target.value)}
              placeholder="type, layer, or address…"
              aria-label="Filter component types"
              autoComplete="off"
              spellCheck={false}
              className="w-full min-w-0 bg-transparent text-[10.5px] text-ink outline-none placeholder:text-dim"
            />
          </span>
        </label>

        <div className="ml-auto flex flex-wrap items-center gap-1.5">
          <button
            type="button"
            onClick={handleExpandAll}
            className="h-[30px] rounded-lg border border-line px-2.5 text-[10px] font-semibold text-muted transition hover:bg-soft hover:text-ink"
          >
            Expand all
          </button>
          <button
            type="button"
            onClick={handleCollapseAll}
            className="h-[30px] rounded-lg border border-line px-2.5 text-[10px] font-semibold text-muted transition hover:bg-soft hover:text-ink"
          >
            Collapse all
          </button>
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-x-4 gap-y-1.5 border-b border-line-2 bg-canvas/25 px-4 py-2 text-[9.5px] text-dim">
        <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
          <code className={TOKEN_CLASS.boundary}>{"{boundary}"}</code> non-standard
          boundary
        </span>
        <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
          <code className={STANDARD_TOKEN_CLASS}>shared</code>
          <code className={STANDARD_TOKEN_CLASS}>composition</code> standard boundary ·
          real path
        </span>
        <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
          <code className={TOKEN_CLASS.component}>{"{component}"}</code> component id
          placeholder
        </span>
        <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
          <code className={TOKEN_CLASS.placeholder}>{"{relativePath}"}</code> free text
          placeholder
        </span>
        <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
          <span
            aria-hidden="true"
            style={{ backgroundColor: "var(--cw-layer-presentation)" }}
            className="size-2 shrink-0 rounded-[3px]"
          />
          colored pill = layer of the component type
        </span>
      </div>

      <div className="max-h-[clamp(300px,56vh,560px)] overflow-auto overscroll-contain bg-canvas/25 px-3 py-2.5">
        <div className="mb-1.5 flex flex-wrap items-center gap-2 rounded-[7px] border border-line-2 bg-panel/80 px-2.5 py-[7px]">
          <Folder aria-hidden="true" className="size-3.5 shrink-0 text-brand" />
          <span className="text-[10.5px] font-semibold text-ink">workspace root</span>
          <code className="rounded-[5px] border border-brand/25 bg-brand-soft px-1.5 py-px font-mono text-[9.5px] text-brand">
            ./
          </code>
          <span className="ml-auto text-[9.5px] text-dim">{summary}</span>
        </div>

        {model.matchedTypes === 0 ? (
          <div className="px-2.5 py-5 text-center text-[11px] text-muted">
            {model.filtered
              ? `No component types match “${filter.trim()}”.`
              : "This architecture has no component types yet."}
          </div>
        ) : (
          <div className="ml-[11px] border-l border-line pl-[9px]">
            {model.nodes.map((node) => (
              <TreeNodeView key={node.key} node={node} context={context} />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

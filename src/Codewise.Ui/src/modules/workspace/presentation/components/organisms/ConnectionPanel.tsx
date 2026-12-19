import { useEffect, useRef, useState, type ReactNode } from "react";
import { Check, Copy } from "lucide-react";

import type { WorkspaceDto } from "@/modules/shared/application/model/dtos/workspace";
import { SectionCard } from "@/modules/shared/presentation/components/ui";
import { cn } from "@/modules/shared/presentation/utils/cn";

export interface ConnectionPanelProps {
  workspace: WorkspaceDto | null;
  status?: ReactNode;
  detail?: string;
  className?: string;
}

/** The two addresses a client needs: where the workspace lives and how MCP reaches it. */
export function ConnectionPanel({
  workspace,
  status,
  detail,
  className,
}: ConnectionPanelProps) {
  return (
    <SectionCard
      title="Connection"
      description="Where this workspace lives, the endpoint MCP clients connect to, and the instruction to give your agent."
      actions={status}
      className={className}
    >
      <div className="grid gap-2">
        <ConnectionRow
          label="Workspace path"
          value={workspace?.sourceDirectory ?? null}
          missing="Workspace directory not reported"
        />
        <ConnectionRow
          label="MCP endpoint"
          value={workspace?.mcpEndpoint ?? null}
          missing="Start the Codewise host to get the endpoint"
        />
      </div>

      {workspace?.agentInstruction ? (
        <AgentInstructionBlock value={workspace.agentInstruction} />
      ) : null}

      {detail ? <p className="mt-2 text-[9.5px] text-dim">{detail}</p> : null}

      <p className="mt-3 border-t border-line-2 pt-2.5 text-[10px] text-dim">
        Point an MCP client (Claude, Cursor, VS Code) at the endpoint. The host
        prints the same address on startup. Paste the agent instruction into
        your agent's system prompt or AGENTS.md so it reads the Codewise guide
        resource before editing code.
      </p>
    </SectionCard>
  );
}

function useCopyFeedback(value: string | null | undefined) {
  const [copied, setCopied] = useState(false);
  const timer = useRef<number | null>(null);

  useEffect(
    () => () => {
      if (timer.current !== null) {
        window.clearTimeout(timer.current);
      }
    },
    [],
  );

  const copy = async () => {
    if (!value) {
      return;
    }

    if (await writeClipboard(value)) {
      setCopied(true);
      if (timer.current !== null) {
        window.clearTimeout(timer.current);
      }
      timer.current = window.setTimeout(() => setCopied(false), 1500);
    } else {
      setCopied(false);
    }
  };

  return { copied, copy };
}

function AgentInstructionBlock({ value }: { value: string }) {
  const { copied, copy } = useCopyFeedback(value);

  return (
    <div className="mt-2 rounded-lg border border-line-2 bg-soft/40 px-2.5 py-2">
      <div className="flex items-start gap-2.5">
        <div className="min-w-0 flex-1">
          <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
            Agent instruction
          </p>
          <p className="mt-1 whitespace-pre-wrap break-words font-mono text-[9.5px] leading-relaxed text-ink/80">
            {value}
          </p>
        </div>
        <button
          type="button"
          onClick={copy}
          aria-label={
            copied ? "Agent instruction copied" : "Copy agent instruction"
          }
          title={copied ? "Copied" : "Copy agent instruction"}
          className="grid size-6 shrink-0 place-items-center rounded-md text-dim transition hover:bg-soft hover:text-ink"
        >
          {copied ? (
            <Check aria-hidden="true" className="size-3.5 text-brand" />
          ) : (
            <Copy aria-hidden="true" className="size-3.5" />
          )}
        </button>
      </div>
    </div>
  );
}

function ConnectionRow({
  label,
  value,
  missing,
}: {
  label: string;
  value: string | null;
  missing: string;
}) {
  const { copied, copy } = useCopyFeedback(value);

  return (
    <div className="flex items-center gap-2.5 rounded-lg border border-line-2 bg-soft/40 px-2.5 py-2">
      <div className="min-w-0 flex-1">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          {label}
        </p>
        <p
          className={cn(
            "mt-0.5 truncate font-mono text-[10.5px]",
            value ? "text-ink/80" : "text-dim",
          )}
          title={value ?? undefined}
        >
          {value ?? missing}
        </p>
      </div>
      <button
        type="button"
        onClick={copy}
        disabled={!value}
        aria-label={copied ? `${label} copied` : `Copy ${label.toLowerCase()}`}
        title={copied ? "Copied" : `Copy ${label.toLowerCase()}`}
        className="grid size-6 shrink-0 place-items-center rounded-md text-dim transition hover:bg-soft hover:text-ink disabled:pointer-events-none disabled:opacity-40"
      >
        {copied ? (
          <Check aria-hidden="true" className="size-3.5 text-brand" />
        ) : (
          <Copy aria-hidden="true" className="size-3.5" />
        )}
      </button>
    </div>
  );
}

/**
 * The Clipboard API is denied outside secure contexts and in some embedded browsers, so the
 * selection-based command remains the fallback that keeps the button useful.
 */
async function writeClipboard(text: string): Promise<boolean> {
  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(text);
      return true;
    }
  } catch {
    // Fall through to the legacy command.
  }

  const area = document.createElement("textarea");
  area.value = text;
  area.setAttribute("readonly", "");
  area.style.position = "fixed";
  area.style.opacity = "0";
  document.body.appendChild(area);
  area.select();

  try {
    return document.execCommand("copy");
  } catch {
    return false;
  } finally {
    document.body.removeChild(area);
  }
}

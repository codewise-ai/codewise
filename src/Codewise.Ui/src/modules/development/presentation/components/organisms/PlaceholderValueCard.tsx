import { useEffect, useMemo, useState } from "react";
import { AlertTriangle, Plus, RotateCcw, Trash2 } from "lucide-react";

import type { DeclaredPlaceholderDto } from "@/modules/software-architecture";
import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  ErrorAlert,
  LoadingPanel,
} from "@/modules/shared/presentation/components/ui";
import {
  defaultValueForShape,
  isRootManyScalarUnsupported,
  isSamePlaceholderValue,
  parsePlaceholderContent,
  serializePlaceholderContent,
  validatePlaceholderValue,
  type PlaceholderShape,
} from "../../../application/services/placeholder-value";
import type { PlaceholderValueDto } from "../../../application/model/dtos/development";
import { shortSha } from "../../utils/format";

export interface PlaceholderValueCardProps {
  placeholder: DeclaredPlaceholderDto;
  value: PlaceholderValueDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  saveErrors: ApplicationError[] | null;
  saving: boolean;
  onSave: (content: string) => Promise<boolean>;
  onReload: () => void;
}

/**
 * One editable placeholder value: parses the stored content into a typed draft,
 * renders declaration-driven inputs, and writes the canonical asset back with
 * the hash the card was read with.
 */
export function PlaceholderValueCard({
  placeholder,
  value,
  loading,
  errors,
  saveErrors,
  saving,
  onSave,
  onReload,
}: PlaceholderValueCardProps) {
  const initial = useMemo(
    () => parsePlaceholderContent(value?.content ?? null, placeholder),
    [value?.content, placeholder],
  );
  const [draft, setDraft] = useState<unknown>(initial);

  useEffect(() => {
    setDraft(initial);
  }, [initial]);

  const validation = validatePlaceholderValue(placeholder, draft);
  const dirty = !isSamePlaceholderValue(draft, initial);
  const unsupported = isRootManyScalarUnsupported(placeholder);
  const stored = value?.content !== null && value?.content !== undefined;
  const canSave =
    !unsupported && !loading && dirty && validation.length === 0;

  const submit = async () => {
    if (!canSave) {
      return;
    }

    await onSave(serializePlaceholderContent(draft, placeholder));
  };

  return (
    <section className="rounded-xl border border-line bg-panel p-3">
      <header className="flex flex-wrap items-center gap-2">
        <strong className="font-mono text-[11px] font-semibold text-ink">
          {placeholder.id}
        </strong>
        <span className="text-[10px] text-dim">{placeholder.name}</span>
        <Badge color="ghost" variant="outline" size="xs">
          {placeholder.valueType}
        </Badge>
        {placeholder.many ? (
          <Badge color="ghost" variant="outline" size="xs">
            many
          </Badge>
        ) : null}
        <span className="ml-auto flex items-center gap-2">
          {value?.sha256 ? (
            <code
              className="font-mono text-[8.5px] text-dim"
              title={value.sha256}
            >
              sha-256 {shortSha(value.sha256)}
            </code>
          ) : null}
          {errors ? (
            <Badge color="warning" size="xs">
              unreadable
            </Badge>
          ) : stored ? (
            <Badge color="success" size="xs">
              stored
            </Badge>
          ) : (
            <Badge color="ghost" variant="outline" size="xs">
              not set
            </Badge>
          )}
        </span>
      </header>

      {loading ? (
        <LoadingPanel
          label="Reading the value"
          className="mt-2 min-h-16"
        />
      ) : (
        <div className="mt-2 space-y-2">
          {errors ? (
            <ErrorAlert
              errors={errors}
              title="The stored value could not be read"
              className="text-[10px]"
            />
          ) : null}

          {stored && value?.content && placeholder.valueType === "record" ? (
            <details className="rounded-lg border border-line/70 bg-soft px-2.5 py-2">
              <summary className="cursor-pointer text-[9px] font-semibold tracking-[0.5px] text-dim uppercase">
                Stored content
              </summary>
              <pre className="mt-1.5 max-h-40 overflow-auto font-mono text-[9.5px] whitespace-pre-wrap text-muted">
                {value.content}
              </pre>
            </details>
          ) : null}

          <ValueEditor
            shape={placeholder}
            value={draft}
            onChange={setDraft}
            depth={0}
          />

          {validation.length > 0 ? (
            <ul className="space-y-0.5 rounded-lg bg-danger/5 px-2.5 py-1.5 text-[9.5px] text-danger">
              {validation.map((message) => (
                <li key={message}>{message}</li>
              ))}
            </ul>
          ) : null}

          {unsupported ? (
            <p className="flex items-start gap-1.5 rounded-lg border border-amber/30 bg-amber/10 px-2.5 py-2 text-[9.5px] leading-relaxed text-amber">
              <AlertTriangle aria-hidden="true" className="mt-0.5 size-3 shrink-0" />
              The host cannot store a multi-value {placeholder.valueType}
              placeholder yet; this card is read-only.
            </p>
          ) : null}

          {errors ? (
            <p className="text-[9px] leading-relaxed text-dim">
              Writing now replaces the stored asset without the hash check.
            </p>
          ) : null}

          {saveErrors ? (
            <ErrorAlert
              errors={saveErrors}
              title="The value was not saved"
              className="text-[10px]"
            />
          ) : null}

          <div className="flex flex-wrap items-center gap-2">
            <Button
              size="sm"
              loading={saving}
              disabled={!canSave}
              title={
                unsupported
                  ? "Multi-value scalar placeholders are not supported by the host"
                  : validation.length > 0
                    ? "Fix the value before saving"
                    : !dirty
                      ? "The value is unchanged"
                      : undefined
              }
              onClick={() => void submit()}
            >
              {stored ? "Save value" : "Store value"}
            </Button>
            <Button
              size="sm"
              variant="outline"
              disabled={!dirty || saving}
              onClick={() => setDraft(initial)}
            >
              Reset
            </Button>
            {errors ? (
              <Button
                size="sm"
                variant="ghost"
                icon={<RotateCcw aria-hidden="true" className="size-3" />}
                disabled={loading}
                onClick={onReload}
              >
                Reload
              </Button>
            ) : null}
          </div>
        </div>
      )}
    </section>
  );
}

function ValueEditor({
  shape,
  value,
  onChange,
  depth,
}: {
  shape: PlaceholderShape;
  value: unknown;
  onChange: (value: unknown) => void;
  depth: number;
}) {
  if (shape.many) {
    return (
      <ManyEditor
        shape={shape}
        value={Array.isArray(value) ? value : []}
        onChange={onChange}
        depth={depth}
      />
    );
  }

  return (
    <SingleValueEditor
      shape={shape}
      value={value}
      onChange={onChange}
      depth={depth}
    />
  );
}

function SingleValueEditor({
  shape,
  value,
  onChange,
  depth,
}: {
  shape: PlaceholderShape;
  value: unknown;
  onChange: (value: unknown) => void;
  depth: number;
}) {
  if (shape.valueType === "record") {
    return (
      <RecordEditor
        shape={shape}
        value={value}
        onChange={onChange}
        depth={depth}
      />
    );
  }

  if (shape.valueType === "boolean") {
    return (
      <select
        value={value === true ? "true" : "false"}
        onChange={(event) => onChange(event.target.value === "true")}
        className="h-7 w-32 rounded-lg border border-line bg-panel-2 px-1.5 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
      >
        <option value="true">true</option>
        <option value="false">false</option>
      </select>
    );
  }

  if (shape.valueType === "number") {
    return (
      <input
        type="number"
        step="any"
        value={typeof value === "number" ? String(value) : ""}
        onChange={(event) =>
          onChange(
            event.target.value === "" ? "" : Number(event.target.value),
          )
        }
        className="h-7 w-32 rounded-lg border border-line bg-panel-2 px-2 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
      />
    );
  }

  const text = typeof value === "string" ? value : "";
  if (depth === 0) {
    return (
      <textarea
        rows={3}
        value={text}
        onChange={(event) => onChange(event.target.value)}
        className="w-full rounded-lg border border-line bg-panel-2 p-2 font-mono text-[10.5px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
      />
    );
  }

  return (
    <input
      type="text"
      value={text}
      onChange={(event) => onChange(event.target.value)}
      className="h-7 w-full rounded-lg border border-line bg-panel-2 px-2 font-mono text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
    />
  );
}

function RecordEditor({
  shape,
  value,
  onChange,
  depth,
}: {
  shape: PlaceholderShape;
  value: unknown;
  onChange: (value: unknown) => void;
  depth: number;
}) {
  const record =
    value && typeof value === "object" && !Array.isArray(value)
      ? (value as Record<string, unknown>)
      : {};

  return (
    <div className="rounded-lg border border-line/70 bg-panel-2/40 p-2.5">
      {shape.fields.length === 0 ? (
        <p className="text-[9.5px] text-dim">
          This record declares no fields.
        </p>
      ) : (
        <div className="space-y-2">
          {shape.fields.map((field) => (
            <div key={field.id}>
              <div className="mb-1 flex flex-wrap items-center gap-1.5">
                <span className="font-mono text-[9px] text-muted">
                  {field.id}
                </span>
                {field.name ? (
                  <span className="text-[8.5px] text-dim">{field.name}</span>
                ) : null}
                <Badge color="ghost" variant="outline" size="xs">
                  {field.valueType}
                </Badge>
                {field.many ? (
                  <Badge color="ghost" variant="outline" size="xs">
                    many
                  </Badge>
                ) : null}
                {field.required === false ? (
                  <Badge color="ghost" variant="outline" size="xs">
                    optional
                  </Badge>
                ) : null}
              </div>
              <ValueEditor
                shape={field}
                value={record[field.id]}
                onChange={(next) =>
                  onChange({ ...record, [field.id]: next })
                }
                depth={depth + 1}
              />
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

function ManyEditor({
  shape,
  value,
  onChange,
  depth,
}: {
  shape: PlaceholderShape;
  value: unknown[];
  onChange: (value: unknown[]) => void;
  depth: number;
}) {
  const itemShape = useMemo(
    () => ({ ...shape, many: false }),
    [shape],
  );

  return (
    <div className="rounded-lg border border-line/70 bg-panel-2/40 p-2.5">
      <div className="mb-1.5 flex items-center justify-between">
        <span className="text-[8.5px] font-semibold tracking-[0.5px] text-dim uppercase">
          {value.length} {value.length === 1 ? "item" : "items"}
        </span>
        <Button
          size="xs"
          variant="ghost"
          icon={<Plus aria-hidden="true" className="size-3" />}
          onClick={() =>
            onChange([...value, defaultValueForShape(itemShape)])
          }
        >
          Add item
        </Button>
      </div>

      {value.length === 0 ? (
        <p className="py-1 text-center text-[9.5px] text-dim">
          No items; add one to build the list.
        </p>
      ) : (
        <div className="space-y-1.5">
          {value.map((item, index) => (
            <div key={index} className="flex items-start gap-1.5">
              <div className="min-w-0 flex-1">
                <SingleValueEditor
                  shape={itemShape}
                  value={item}
                  onChange={(next) =>
                    onChange(
                      value.map((current, currentIndex) =>
                        currentIndex === index ? next : current,
                      ),
                    )
                  }
                  depth={depth}
                />
              </div>
              <Button
                size="xs"
                variant="ghost"
                title="Remove this item"
                onClick={() =>
                  onChange(
                    value.filter((_, currentIndex) => currentIndex !== index),
                  )
                }
              >
                <Trash2 aria-hidden="true" className="size-3" />
              </Button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

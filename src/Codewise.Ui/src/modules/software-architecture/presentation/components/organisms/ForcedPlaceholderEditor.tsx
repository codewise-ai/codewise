import { useState } from "react";

import { Button, CreateDialog } from "@/modules/shared/presentation/components/ui";
import type {
  PlaceholderDto,
  PlaceholderFieldDto,
} from "../../../application/model/dtos/architecture-design";

export interface ForcedPlaceholderEntry {
  enabled: boolean;
  value: unknown;
}

export type ForcedPlaceholderValues = Record<string, ForcedPlaceholderEntry>;

type PlaceholderShape = PlaceholderDto | PlaceholderFieldDto;

function defaultValueForType(
  valueType: string,
  many: boolean,
  fields: PlaceholderFieldDto[],
): unknown {
  if (many) {
    return [];
  }

  switch (valueType) {
    case "number":
      return 0;
    case "boolean":
      return false;
    case "record": {
      const record: Record<string, unknown> = {};
      for (const field of fields) {
        record[field.id] = defaultValueForType(
          field.valueType,
          field.many,
          field.fields,
        );
      }
      return record;
    }
    default:
      return "";
  }
}

function defaultValueForShape(shape: PlaceholderShape): unknown {
  return defaultValueForType(
    shape.valueType,
    shape.many,
    "fields" in shape && shape.fields ? shape.fields : [],
  );
}

function defaultValueForSingle(shape: PlaceholderShape): unknown {
  return defaultValueForType(shape.valueType, false, shape.fields ?? []);
}

export function parseForcedPlaceholderValues(
  placeholders: PlaceholderDto[],
  stored: Array<{ id: string; content: string }>,
): ForcedPlaceholderValues {
  const byId = new Map(stored.map((value) => [value.id, value.content]));
  const result: ForcedPlaceholderValues = {};
  for (const placeholder of placeholders) {
    const raw = byId.get(placeholder.id);
    if (raw === undefined) {
      continue;
    }

    let value: unknown;
    try {
      value = JSON.parse(raw.trim());
    } catch {
      value = raw;
    }

    result[placeholder.id] = { enabled: true, value };
  }

  return result;
}

export function serializeForcedPlaceholderValues(
  placeholders: PlaceholderDto[],
  values: ForcedPlaceholderValues,
): Record<string, string> {
  const result: Record<string, string> = {};
  for (const placeholder of placeholders) {
    const entry = values[placeholder.id];
    if (!entry?.enabled) {
      continue;
    }

    result[placeholder.id] = `${JSON.stringify(entry.value ?? defaultValueForShape(placeholder))}\n`;
  }

  return result;
}

export interface ForcedPlaceholderEditorProps {
  placeholders: PlaceholderDto[];
  values: ForcedPlaceholderValues;
  onChange: (values: ForcedPlaceholderValues) => void;
}

export function ForcedPlaceholderEditor({
  placeholders,
  values,
  onChange,
}: ForcedPlaceholderEditorProps) {
  if (placeholders.length === 0) {
    return null;
  }

  const updateEntry = (id: string, next: ForcedPlaceholderEntry) =>
    onChange({ ...values, [id]: next });

  return (
    <div className="mt-4">
      <div className="flex items-baseline justify-between gap-2">
        <p className="text-[8.5px] font-semibold tracking-[0.6px] text-dim uppercase">
          Forced placeholder values
        </p>
        <p className="text-[9px] text-dim">
          Only enabled values are stored on the slot.
        </p>
      </div>
      <div className="mt-2 grid gap-2.5 lg:grid-cols-2">
        {placeholders.map((placeholder) => {
          const entry = values[placeholder.id] ?? {
            enabled: false,
            value: defaultValueForShape(placeholder),
          };
          return (
            <div
              key={placeholder.id}
              className="rounded-xl border border-line bg-panel-2/60 p-2.5"
            >
              <div className="flex items-start justify-between gap-2">
                <div className="min-w-0">
                  <p className="truncate font-mono text-[10.5px] font-semibold text-ink">
                    {placeholder.id}
                  </p>
                  <p className="mt-0.5 text-[9px] text-dim">
                    {placeholder.name} · {placeholder.valueType}
                    {placeholder.many ? "[]" : ""}
                  </p>
                </div>
                <label className="flex shrink-0 items-center gap-1.5 text-[9.5px] text-muted">
                  <input
                    type="checkbox"
                    checked={entry.enabled}
                    onChange={(event) =>
                      updateEntry(placeholder.id, {
                        enabled: event.target.checked,
                        value: entry.enabled
                          ? entry.value
                          : entry.value ?? defaultValueForShape(placeholder),
                      })
                    }
                    className="size-3.5 rounded border-line bg-panel"
                  />
                  Force
                </label>
              </div>
              {entry.enabled ? (
                <div className="mt-2">
                  <ShapeValueEditor
                    shape={placeholder}
                    value={entry.value}
                    path={placeholder.id}
                    onChange={(value) =>
                      updateEntry(placeholder.id, { enabled: true, value })
                    }
                  />
                </div>
              ) : null}
            </div>
          );
        })}
      </div>
    </div>
  );
}

function ShapeValueEditor({
  shape,
  value,
  path,
  onChange,
}: {
  shape: PlaceholderShape;
  value: unknown;
  path: string;
  onChange: (value: unknown) => void;
}) {
  if (shape.many) {
    const items = Array.isArray(value) ? value : [];
    const singleShape = { ...shape, many: false } as PlaceholderShape;
    return (
      <div className="space-y-1.5">
        {items.map((item, index) => (
          <div
            key={index}
            className="flex items-start gap-1.5 rounded-lg border border-line bg-panel p-1.5"
          >
            <span className="mt-1 w-5 shrink-0 text-center font-mono text-[9px] text-dim">
              {index}
            </span>
            <div className="min-w-0 flex-1">
              <ShapeValueEditor
                shape={singleShape}
                value={item}
                path={`${path}[${index}]`}
                onChange={(next) => {
                  const copy = [...items];
                  copy[index] = next;
                  onChange(copy);
                }}
              />
            </div>
            <Button
              size="xs"
              variant="ghost"
              type="button"
              title="Remove item"
              onClick={() => onChange(items.filter((_, i) => i !== index))}
            >
              ×
            </Button>
          </div>
        ))}
        <Button
          size="xs"
          variant="outline"
          type="button"
          onClick={() => onChange([...items, defaultValueForSingle(shape)])}
        >
          + Add item
        </Button>
      </div>
    );
  }

  switch (shape.valueType) {
    case "number":
      return (
        <input
          type="number"
          step="any"
          value={typeof value === "number" ? value : Number(value ?? 0)}
          onChange={(event) =>
            onChange(
              event.target.value === "" ? 0 : Number(event.target.value),
            )
          }
          className="h-7 w-full rounded-lg border border-line bg-panel px-2 text-[10.5px] text-ink focus:border-brand/60 focus:outline-none"
        />
      );
    case "boolean":
      return (
        <label className="flex items-center gap-2 text-[10px] text-muted">
          <input
            type="checkbox"
            checked={value === true}
            onChange={(event) => onChange(event.target.checked)}
            className="size-3.5 rounded border-line bg-panel"
          />
          {value === true ? "true" : "false"}
        </label>
      );
    case "file":
      return (
        <FileValueField
          label={path}
          value={typeof value === "string" ? value : String(value ?? "")}
          onChange={onChange}
        />
      );
    case "record":
      return (
        <RecordValueEditor
          shape={shape}
          value={value}
          path={path}
          onChange={onChange}
        />
      );
    default:
      return (
        <textarea
          rows={2}
          value={typeof value === "string" ? value : String(value ?? "")}
          onChange={(event) => onChange(event.target.value)}
          className="w-full rounded-lg border border-line bg-panel px-2 py-1 font-mono text-[10px] text-ink focus:border-brand/60 focus:outline-none"
        />
      );
  }
}

function RecordValueEditor({
  shape,
  value,
  path,
  onChange,
}: {
  shape: PlaceholderShape;
  value: unknown;
  path: string;
  onChange: (value: unknown) => void;
}) {
  const record =
    value && typeof value === "object" && !Array.isArray(value)
      ? (value as Record<string, unknown>)
      : {};
  const fields = shape.fields ?? [];

  return (
    <div className="grid gap-1.5 sm:grid-cols-2">
      {fields.map((field) => {
        const fieldValue =
          record[field.id] ?? defaultValueForType(field.valueType, field.many, field.fields);
        return (
          <div key={field.id}>
            <p className="mb-0.5 flex items-center gap-1 font-mono text-[9px] text-muted">
              {field.id}
              {field.required ? <span className="text-danger">*</span> : null}
              <span className="font-sans text-dim">
                {field.valueType}
                {field.many ? "[]" : ""}
              </span>
            </p>
            <ShapeValueEditor
              shape={field}
              value={fieldValue}
              path={`${path}.${field.id}`}
              onChange={(next) =>
                onChange({
                  ...record,
                  [field.id]: next,
                })
              }
            />
          </div>
        );
      })}
    </div>
  );
}

function FileValueField({
  label,
  value,
  onChange,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
}) {
  const [open, setOpen] = useState(false);
  const [draft, setDraft] = useState(value);
  const preview = value.length > 64 ? `${value.slice(0, 61)}...` : value;

  return (
    <>
      <div className="flex items-center gap-2 rounded-lg border border-line bg-panel px-2 py-1">
        <span className="min-w-0 flex-1 truncate font-mono text-[9.5px] text-muted">
          {preview.length > 0 ? preview.replace(/\n/g, " ↵ ") : "Empty file value"}
        </span>
        <Button
          size="xs"
          variant="outline"
          type="button"
          onClick={() => {
            setDraft(value);
            setOpen(true);
          }}
        >
          Open file
        </Button>
      </div>
      {open ? (
        <CreateDialog
          title={`File value — ${label}`}
          description="The file content is stored in the same placeholder-value engine as other file values."
          onClose={() => setOpen(false)}
          errors={null}
          panelClassName="max-w-2xl"
        >
          <textarea
            autoFocus
            rows={14}
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            className="w-full rounded-lg border border-line bg-panel-2 px-2.5 py-2 font-mono text-[10.5px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
          />
          <div className="mt-3 flex gap-2">
            <Button
              size="sm"
              type="button"
              onClick={() => {
                onChange(draft);
                setOpen(false);
              }}
            >
              Apply file value
            </Button>
            <Button
              size="sm"
              variant="outline"
              type="button"
              onClick={() => setOpen(false)}
            >
              Cancel
            </Button>
          </div>
        </CreateDialog>
      ) : null}
    </>
  );
}

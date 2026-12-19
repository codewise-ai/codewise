import type { DeclaredPlaceholderDto } from "@/modules/software-architecture";

/**
 * Structural view of a declared placeholder nested inside a record field. The
 * type page's `DeclaredFieldDto` and `DeclaredPlaceholderDto` both satisfy it.
 */
export interface PlaceholderShape {
  id: string;
  name?: string | null;
  valueType: string;
  many: boolean;
  fields: PlaceholderShape[];
  required?: boolean | null;
}

/**
 * Placeholder values travel as JSON documents. The host formats the stored value
 * as JSON text and parses JSON on write, so this module owns the JSON text
 * boundary and the default shape of a value that has not been stored yet. The
 * editor works on a typed value graph rendered with our own inputs.
 */
export function defaultValueForPlaceholder(
  placeholder: DeclaredPlaceholderDto,
): unknown {
  return defaultValueForShape(placeholder);
}

export function defaultValueForShape(shape: PlaceholderShape): unknown {
  if (shape.many) {
    return [];
  }

  return defaultValueForSingle(shape);
}

export function parsePlaceholderContent(
  content: string | null,
  placeholder: DeclaredPlaceholderDto,
): unknown {
  if (content === null) {
    return defaultValueForPlaceholder(placeholder);
  }

  if (placeholder.many || placeholder.valueType === "record") {
    const parsed = parseStructured(content);
    return parsed === undefined
      ? defaultValueForPlaceholder(placeholder)
      : coerceValue(parsed, placeholder);
  }

  return coerceSingle(content, placeholder);
}

export function serializePlaceholderContent(
  value: unknown,
  placeholder: DeclaredPlaceholderDto,
): string {
  const draft = value ?? defaultValueForPlaceholder(placeholder);
  return `${JSON.stringify(draft, null, 2)}\n`;
}

/**
 * Type-level validation only. Required/unknown-member rules stay with the host
 * binder (the single home of placeholder meaning); the UI prevents obviously
 * unserializable drafts.
 */
export function validatePlaceholderValue(
  placeholder: DeclaredPlaceholderDto,
  value: unknown,
): string[] {
  return validateShape(placeholder, value);
}

export function validateShape(shape: PlaceholderShape, value: unknown): string[] {
  if (shape.many) {
    if (!Array.isArray(value)) {
      return ["Expected a list."];
    }

    return value.flatMap((item, index) =>
      validateSingle(shape, item).map(
        (message) => `Item ${index + 1}: ${message}`,
      ),
    );
  }

  return validateSingle(shape, value);
}

export function isSamePlaceholderValue(a: unknown, b: unknown): boolean {
  return JSON.stringify(a) === JSON.stringify(b);
}

/** Root-level `many` scalars cannot be stored by the current host adapter. */
export function isRootManyScalarUnsupported(
  placeholder: DeclaredPlaceholderDto,
): boolean {
  return placeholder.many && placeholder.valueType !== "record";
}

function defaultValueForSingle(shape: PlaceholderShape): unknown {
  switch (shape.valueType) {
    case "number":
      return 0;
    case "boolean":
      return false;
    case "record":
      return Object.fromEntries(
        shape.fields.map((field) => [field.id, defaultValueForShape(field)]),
      );
    default:
      return "";
  }
}

function coerceValue(value: unknown, shape: PlaceholderShape): unknown {
  if (shape.many) {
    return Array.isArray(value)
      ? value.map((item) => coerceSingle(item, shape))
      : defaultValueForShape(shape);
  }

  return coerceSingle(value, shape);
}

function coerceSingle(value: unknown, shape: PlaceholderShape): unknown {
  switch (shape.valueType) {
    case "number": {
      if (typeof value === "number" && Number.isFinite(value)) {
        return value;
      }

      if (typeof value === "string" && value.trim() !== "") {
        const parsed = Number(value);
        return Number.isFinite(parsed) ? parsed : "";
      }

      return "";
    }
    case "boolean":
      return value === true || value === "true";
    case "record": {
      if (!value || typeof value !== "object" || Array.isArray(value)) {
        return defaultValueForSingle(shape);
      }

      const record = value as Record<string, unknown>;
      return Object.fromEntries(
        shape.fields.map((field) => [
          field.id,
          field.id in record
            ? coerceValue(record[field.id], field)
            : defaultValueForShape(field),
        ]),
      );
    }
    default:
      if (value === null || value === undefined) {
        return "";
      }

      return typeof value === "string" ? value : String(value);
  }
}

function validateSingle(shape: PlaceholderShape, value: unknown): string[] {
  switch (shape.valueType) {
    case "number":
      return typeof value === "number" && Number.isFinite(value)
        ? []
        : ["Enter a number."];
    case "boolean":
      return typeof value === "boolean" ? [] : ["Choose true or false."];
    case "record": {
      if (!value || typeof value !== "object" || Array.isArray(value)) {
        return ["Expected a record."];
      }

      const record = value as Record<string, unknown>;
      return shape.fields.flatMap((field) => {
        if (!(field.id in record)) {
          return [];
        }

        return validateShape(field, record[field.id]).map(
          (message) => `${field.id}: ${message}`,
        );
      });
    }
    default:
      return typeof value === "string" ? [] : ["Enter text."];
  }
}

function parseStructured(content: string): unknown {
  const trimmed = content.trim();
  if (trimmed === "") {
    return undefined;
  }

  try {
    return JSON.parse(trimmed) as unknown;
  } catch {
    return undefined;
  }
}

/**
 * The declared placeholder value kinds the domain supports. This is the single
 * source of truth for request validation and the editor's option lists.
 */
export const PLACEHOLDER_VALUE_TYPES = [
  "text",
  "number",
  "boolean",
  "file",
  "record",
] as const;

export type PlaceholderValueType = (typeof PLACEHOLDER_VALUE_TYPES)[number];

export function isPlaceholderValueType(
  value: string,
): value is PlaceholderValueType {
  return (PLACEHOLDER_VALUE_TYPES as readonly string[]).includes(value);
}

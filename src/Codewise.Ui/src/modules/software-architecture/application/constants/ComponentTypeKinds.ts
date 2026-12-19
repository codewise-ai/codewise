/** The component type kinds the model accepts, shared by validation and the editor. */
export const COMPONENT_TYPE_KINDS = ["concrete", "abstract"] as const;

export type ComponentTypeKind = (typeof COMPONENT_TYPE_KINDS)[number];

export function isComponentTypeKind(
  value: string,
): value is ComponentTypeKind {
  return (COMPONENT_TYPE_KINDS as readonly string[]).includes(value);
}

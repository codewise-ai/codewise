/** The layer kinds the model accepts, shared by validation and the editor. */
export const LAYER_KINDS = ["regular", "bottom", "top"] as const;

export type LayerKind = (typeof LAYER_KINDS)[number];

export function isLayerKind(value: string): value is LayerKind {
  return (LAYER_KINDS as readonly string[]).includes(value);
}

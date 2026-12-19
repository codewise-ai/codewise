import { z } from "zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";
import type { PlaceholderDto } from "../dtos/architecture-design";

/**
 * Request models for a capability-type slot. The required component type is
 * addressed by its model key (`moduleId/layerId/componentTypeId`), exactly like
 * the backend slot.
 */
export function createCapabilitySlotSchema(existingSlotIds: string[]) {
  const identifier = z
    .string()
    .trim()
    .min(1, "An identifier is required.")
    .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE)
    .refine(
      (value) => !existingSlotIds.includes(value),
      "This capability type already has a slot with that id.",
    );

  return z.object({
    slotId: identifier,
    optional: z.boolean(),
    componentTypeKey: z.string().min(1, "Pick the required component type."),
  });
}

export type CreateCapabilitySlotFormInput = z.infer<
  ReturnType<typeof createCapabilitySlotSchema>
>;

export type CreateCapabilitySlotRequest = CreateCapabilitySlotFormInput & {
  placeholderValues: Record<string, string>;
};

/** The transport shape of `POST .../slots`: the key may arrive as null. */
export const CapabilitySlotRequestSchema = z.object({
  slotId: z.string().trim().min(1),
  optional: z.boolean(),
  componentTypeKey: z.string().nullable(),
  placeholderValues: z.record(z.string(), z.string()).optional().default({}),
});

export type CapabilitySlotRequest = z.infer<
  typeof CapabilitySlotRequestSchema
>;

/** Request model for `PUT .../slots/{slotId}`. */
export const UpdateCapabilitySlotSchema = z.object({
  optional: z.boolean(),
  componentTypeKey: z.string().nullable(),
  placeholderValues: z.record(z.string(), z.string()).optional().default({}),
});

export type UpdateCapabilitySlotRequest = z.infer<
  typeof UpdateCapabilitySlotSchema
>;

/** A component type that a slot can require, with its location for the picker label. */
export interface ComponentTypeOption {
  key: string;
  id: string;
  name: string;
  layerId: string;
  layerName: string;
  placeholders: PlaceholderDto[];
}

/** Request to render a component type template for a slot preview. */
export interface PreviewSlotComponentRequest {
  moduleId: string;
  componentId?: string | null;
  componentName?: string | null;
  placeholderValues: Record<string, string>;
  boundaryBindingId?: string | null;
}

/** Input collected from a slot editor or slot row for a component preview. */
export interface SlotPreviewInput {
  layerId: string;
  componentTypeId: string;
  componentTypeName: string;
  componentId: string;
  componentName: string;
  placeholderValues: Record<string, string>;
}

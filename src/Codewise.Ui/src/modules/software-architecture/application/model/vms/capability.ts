import { z } from "zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";

/** One selected slot/component pair of the capability cluster form. */
export const CapabilityFormComponentSchema = z.object({
  slotId: z.string().min(1),
  componentId: z.string(),
});

/**
 * The capability form model: one capability cluster of a capability type. The
 * form carries the id so the dialog can address the capability it edits.
 */
export const CapabilityFormSchema = z.object({
  capabilityId: z
    .string()
    .trim()
    .min(1, "Capability id is required.")
    .max(80, "Capability id is too long.")
    .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE),
  name: z
    .string()
    .trim()
    .min(1, "Name is required.")
    .max(200, "Name is too long."),
  components: z
    .array(CapabilityFormComponentSchema)
    .refine(
      (components) => components.some((component) => component.componentId.length > 0),
      "Pick at least one component.",
    ),
});

export type CapabilityFormInput = z.infer<typeof CapabilityFormSchema>;

export const CapabilityComponentRequestSchema = z.object({
  slotId: z.string().min(1),
  componentId: z.string().min(1),
  layerId: z.string().min(1),
  boundaryId: z.string().min(1),
});

export type CapabilityComponentRequest = z.infer<
  typeof CapabilityComponentRequestSchema
>;

/** Request model for `PUT /api/capabilities/{m}/{t}/{c}` (the id is in the URL). */
export const UpdateCapabilitySchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "Name is required.")
    .max(200, "Name is too long."),
  components: z
    .array(CapabilityComponentRequestSchema)
    .min(1, "Pick at least one component."),
});

export type UpdateCapabilityRequest = z.infer<typeof UpdateCapabilitySchema>;

/** A component that can fill a slot, with its location for the picker label. */
export interface ComponentOption {
  id: string;
  name: string;
  layerId: string;
  layerName: string;
  boundaryId: string;
  boundaryName: string;
  componentTypeId: string;
  componentTypeKey: string | null;
  componentTypeName: string;
}

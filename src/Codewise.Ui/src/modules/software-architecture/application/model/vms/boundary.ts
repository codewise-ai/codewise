import { z } from "zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";

/** Request models for boundary create and update. */

export const CreateBoundarySchema = z.object({
  boundaryId: z
    .string()
    .trim()
    .min(1, "An identifier is required.")
    .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE),
  name: z
    .string()
    .trim()
    .min(1, "The boundary needs a name.")
    .max(120, "Keep the name under 120 characters."),
  parentBoundaryId: z.string().trim().nullable(),
});
export type CreateBoundaryRequest = z.infer<typeof CreateBoundarySchema>;

export const UpdateBoundarySchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "The boundary needs a name.")
    .max(120, "Keep the name under 120 characters."),
  dependencies: z.array(z.string().trim().min(1)).nullable(),
  parentBoundaryId: z.string().nullable().optional(),
});
export type UpdateBoundaryRequest = z.infer<typeof UpdateBoundarySchema>;

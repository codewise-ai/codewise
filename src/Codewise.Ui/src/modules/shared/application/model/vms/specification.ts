import { z } from "zod";

/**
 * Request model for the shared specification PUT. The content is Markdown; the
 * concurrency token is an infrastructure concern and never reaches this model.
 */
export const UpdateSpecificationSchema = z.object({
  content: z
    .string()
    .trim()
    .min(1, "The specification cannot be empty."),
});

export type UpdateSpecificationRequest = z.infer<
  typeof UpdateSpecificationSchema
>;

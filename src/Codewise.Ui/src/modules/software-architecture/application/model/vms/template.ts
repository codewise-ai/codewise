import { z } from "zod";

/**
 * Request model for the path-template and content-template PUTs. Both assets are
 * Scriban text written with SHA-256 concurrency.
 */
export const UpdateTemplateSchema = z.object({
  content: z.string().min(1, "The template cannot be empty."),
  expectedSha256: z.string().nullable(),
});

export type UpdateTemplateRequest = z.infer<typeof UpdateTemplateSchema>;

import { z } from "zod";

/**
 * Request model for one placeholder value PUT. The content is JSON text and the
 * hash is the one the card was read with; `null` means "write without a check".
 */
export const UpdatePlaceholderValueSchema = z.object({
  content: z.string(),
  expectedSha256: z.string().nullable(),
});

export type UpdatePlaceholderValueRequest = z.infer<
  typeof UpdatePlaceholderValueSchema
>;

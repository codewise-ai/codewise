import { z } from "zod";

/**
 * The metadata a component owns: its name and the boundary it belongs to.
 * This is the single validation home for `PUT /api/components/{m}/{l}/{t}/{c}`.
 */
export const UpdateComponentSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "Name is required.")
    .max(200, "Name is too long."),
  boundaryBindingId: z.string().min(1, "Choose a boundary binding."),
});

export type UpdateComponentRequest = z.infer<typeof UpdateComponentSchema>;

import { z } from "zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";

import { isPlaceholderValueType } from "../../constants/PLACEHOLDER_VALUE_TYPES";
import type { DeclaredPlaceholderDto } from "../dtos/architecture-design";

/**
 * Request models for component type editing. Every write goes through one of these
 * schemas; the templates are Scriban and therefore validated as non-empty strings.
 */

export const COMPONENT_CARDINALITIES = [
  "many",
  "one-per-boundary",
  "one-per-layer",
  "one-per-module",
] as const;

export const UpdateComponentTypeGeneralSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "The component type needs a name.")
    .max(120, "Keep the name under 120 characters."),
  kind: z
    .string()
    .trim()
    .min(1, "Pick a kind.")
    .max(40, "Keep the kind under 40 characters."),
  requiresTemplate: z.boolean(),
  cardinality: z.enum(COMPONENT_CARDINALITIES),
});
export type UpdateComponentTypeGeneralRequest = z.infer<
  typeof UpdateComponentTypeGeneralSchema
>;

export const UpdateComponentTypePathTemplateSchema = z.object({
  content: z
    .string()
    .trim()
    .min(1, "The path template cannot be empty."),
});
export type UpdateComponentTypePathTemplateRequest = z.infer<
  typeof UpdateComponentTypePathTemplateSchema
>;

export const UpdateComponentTypeContentTemplateSchema = z.object({
  content: z.string().min(1, "The content template cannot be empty."),
});
export type UpdateComponentTypeContentTemplateRequest = z.infer<
  typeof UpdateComponentTypeContentTemplateSchema
>;

/** Request model for the plain-text sample guide. Samples are never rendered. */
export const UpdateComponentTypeSampleSchema = z.object({
  content: z.string().min(1, "The sample cannot be empty."),
});
export type UpdateComponentTypeSampleRequest = z.infer<
  typeof UpdateComponentTypeSampleSchema
>;

/** One nested field of a record placeholder (recursive, mirrors `DeclaredField`). */
export interface ComponentTypePlaceholderFieldVm {
  id: string;
  valueType: string;
  name: string | null;
  required: boolean;
  many: boolean;
  fields: ComponentTypePlaceholderFieldVm[];
}

export interface ComponentTypePlaceholdersVm {
  placeholders: Array<{
    id: string;
    name: string;
    valueType: string;
    many: boolean;
    fields: ComponentTypePlaceholderFieldVm[];
  }>;
}

const identifier = z
  .string()
  .trim()
  .min(1, "An identifier is required.")
  .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE);

const placeholderFieldSchema: z.ZodType<ComponentTypePlaceholderFieldVm> =
  z.lazy(() =>
    z.object({
      id: identifier,
      valueType: z
        .string()
        .min(1)
        .refine((value): boolean => isPlaceholderValueType(value), "Pick text, number, boolean, file or record."),
      name: z.string().trim().nullable(),
      required: z.boolean(),
      many: z.boolean(),
      fields: z.array(placeholderFieldSchema),
    }),
  );

export const UpdateComponentTypePlaceholdersSchema = z.object({
  placeholders: z
    .array(
      z
        .object({
          id: identifier,
          name: z
            .string()
            .trim()
            .min(1, "The placeholder needs a display name."),
          valueType: z
            .string()
            .min(1)
            .refine(
              (value): boolean => isPlaceholderValueType(value),
              "Pick text, number, boolean, file or record.",
            ),
          many: z.boolean(),
          fields: z.array(placeholderFieldSchema),
        })
        .superRefine((placeholder, ctx) => {
          if (placeholder.valueType === "record" && placeholder.fields.length === 0) {
            ctx.addIssue({
              code: z.ZodIssueCode.custom,
              path: ["fields"],
              message: "A record placeholder must declare at least one field.",
            });
          }

          if (placeholder.valueType !== "record" && placeholder.fields.length > 0) {
            ctx.addIssue({
              code: z.ZodIssueCode.custom,
              path: ["fields"],
              message: `${placeholder.valueType} placeholders cannot declare fields.`,
            });
          }
        }),
    )
    .superRefine((placeholders, ctx) => {
      const seen = new Set<string>();
      placeholders.forEach((placeholder, index) => {
        if (seen.has(placeholder.id)) {
          ctx.addIssue({
            code: z.ZodIssueCode.custom,
            path: [index, "id"],
            message: `The placeholder '${placeholder.id}' is declared more than once.`,
          });
        }

        seen.add(placeholder.id);
      });
    }),
});
export type UpdateComponentTypePlaceholdersRequest = z.infer<
  typeof UpdateComponentTypePlaceholdersSchema
>;

/**
 * Request model for the component-type metadata PUT. The metadata form and the
 * placeholders editor validate their own fields; this shape is what the port
 * accepts, and the declared placeholders travel unchanged when only metadata
 * changes.
 */
export interface UpdateComponentTypeRequest {
  name: string;
  kind: string;
  baseComponentTypeKey: string | null;
  placeholders: DeclaredPlaceholderDto[] | null;
  requiresTemplate: boolean;
  cardinality: string;
}

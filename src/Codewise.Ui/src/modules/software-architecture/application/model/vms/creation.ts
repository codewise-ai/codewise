import { z } from "zod";

import {
  IDENTIFIER_MESSAGE,
  IDENTIFIER_PATTERN,
} from "@/common/model/identifier";
import { isComponentTypeKind } from "../../constants/ComponentTypeKinds";
import { isLayerKind } from "../../constants/LAYER_KINDS";

/** Identifier rules shared by every model item (backend `IdentifierSegment`). */
export const identifierSchema = z
  .string()
  .trim()
  .min(1, "An identifier is required.")
  .regex(IDENTIFIER_PATTERN, IDENTIFIER_MESSAGE);

/** Request model for `POST /api/layers`. */
export const CreateLayerSchema = z.object({
  layerId: identifierSchema,
  name: z
    .string()
    .trim()
    .min(1, "The layer needs a name.")
    .max(120, "Keep the name under 120 characters."),
  kind: z
    .string()
    .min(1)
    .refine((value): boolean => isLayerKind(value), "Pick regular, bottom or top."),
});
export type CreateLayerRequest = z.infer<typeof CreateLayerSchema>;

/** Request model for `PUT /api/layers/{architectureId}/{layerId}`. */
export const EditLayerSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "The layer needs a name.")
    .max(120, "Keep the name under 120 characters."),
  kind: z
    .string()
    .min(1)
    .refine((value): boolean => isLayerKind(value), "Pick regular, bottom or top."),
  dependencies: z.array(z.string()),
});
export type UpdateLayerRequest = z.infer<typeof EditLayerSchema>;

/** Request model for `POST /api/component-types`. */
export const CreateComponentTypeSchema = z.object({
  componentTypeId: identifierSchema,
  name: z
    .string()
    .trim()
    .min(1, "The component type needs a name.")
    .max(120, "Keep the name under 120 characters."),
  kind: z
    .string()
    .min(1)
    .refine((value): boolean => isComponentTypeKind(value), "Pick concrete or abstract."),
  requiresTemplate: z.boolean(),
});
export type CreateComponentTypeFormInput = z.infer<
  typeof CreateComponentTypeSchema
>;

/** The transport shape: the owning layer is carried with the request. */
export type CreateComponentTypeRequest = CreateComponentTypeFormInput & {
  layerId: string;
};

/** Request model for `POST /api/modules`. */
export const CreateModuleSchema = z.object({
  architectureId: z.string().trim().optional(),
  moduleId: identifierSchema,
  name: z
    .string()
    .trim()
    .min(1, "The module needs a name.")
    .max(120, "Keep the name under 120 characters."),
  rootPath: z
    .string()
    .trim()
    .max(260, "Keep the module root under 260 characters.")
    .refine((value): boolean => {
      const normalized = value.replace(/\\/g, "/");
      return !normalized.startsWith("/")
        && !/^[A-Za-z]:/.test(normalized)
        && !normalized.split("/").includes("..");
    }, "Root path must stay inside the workspace."),
});
export type CreateModuleRequest = z.infer<typeof CreateModuleSchema>;

export const CAPABILITY_CARDINALITIES = [
  "many",
  "one-per-boundary",
  "one-per-layer",
  "one-per-module",
] as const;

export const CapabilityCardinalitySchema = z.enum(CAPABILITY_CARDINALITIES);
export type CapabilityCardinality = z.infer<
  typeof CapabilityCardinalitySchema
>;

/** Request model for `POST /api/capability-types`. */
export const CreateCapabilityTypeSchema = z.object({
  capabilityTypeId: identifierSchema,
  name: z
    .string()
    .trim()
    .min(1, "The capability type needs a name.")
    .max(120, "Keep the name under 120 characters."),
  cardinality: CapabilityCardinalitySchema,
});
export type CreateCapabilityTypeRequest = z.infer<
  typeof CreateCapabilityTypeSchema
>;

/** Request model for `PUT /api/capability-types/{architectureId}/{capabilityTypeId}`. */
export const UpdateCapabilityTypeSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "The capability type needs a name.")
    .max(120, "Keep the name under 120 characters."),
  cardinality: CapabilityCardinalitySchema,
});
export type UpdateCapabilityTypeRequest = z.infer<
  typeof UpdateCapabilityTypeSchema
>;

/** Request model for `POST /api/architectures`. */
export const CreateArchitectureSchema = z.object({
  architectureId: identifierSchema,
  name: z
    .string()
    .trim()
    .min(1, "The architecture needs a name.")
    .max(120, "Keep the name under 120 characters."),
});

export type CreateArchitectureRequest = z.infer<typeof CreateArchitectureSchema>;

/** Request model for `PUT /api/architectures/{architectureId}`. */
export const RenameArchitectureSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "The architecture needs a name.")
    .max(120, "Keep the name under 120 characters."),
});

export type RenameArchitectureRequest = z.infer<typeof RenameArchitectureSchema>;

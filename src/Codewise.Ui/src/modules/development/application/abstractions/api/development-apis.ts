import type {
  ComponentDetailsDto,
  PlaceholderValueDto,
} from "../../model/dtos/development";
import type { UpdateComponentRequest } from "../../model/vms/component";
import type { UpdatePlaceholderValueRequest } from "../../model/vms/placeholder-value";

/**
 * The component-authoring port. Reads and writes the metadata plus one
 * placeholder value at a time; component creation is MCP-only, so the port has
 * no create/delete.
 */
export interface DevelopmentApis {
  /** Reads the full component read model; resolves null when it does not exist. */
  getComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
  ): Promise<ComponentDetailsDto | null>;

  /** Updates the component name and boundary; returns the full read model. */
  updateComponent(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    input: UpdateComponentRequest,
  ): Promise<ComponentDetailsDto>;

  /** Reads one placeholder value; content is null when nothing is stored. */
  getPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
  ): Promise<PlaceholderValueDto>;

  /** Creates or updates one placeholder value with SHA-256 concurrency. */
  setPlaceholderValue(
    moduleId: string,
    layerId: string,
    componentTypeId: string,
    componentId: string,
    placeholderId: string,
    update: UpdatePlaceholderValueRequest,
  ): Promise<PlaceholderValueDto>;
}

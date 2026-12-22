import type {
  ArchitectureCatalogDto,
  ModuleDto,
} from "../model/dtos/architecture-design";

/**
 * The Architecture area edits a standalone architecture, so it has no module to read
 * the structure from. Presenting the catalog entry as the owner read model lets the
 * layer and component-type pages render outside a module.
 */
export function architectureAsModule(
  architecture: ArchitectureCatalogDto,
): ModuleDto {
  return {
    id: architecture.id,
    name: architecture.name,
    key: architecture.key ?? null,
    architectureId: architecture.id,
    rootPath: ".",
    boundaries: [],
    layers: architecture.layers,
    capabilityTypes: [],
  };
}

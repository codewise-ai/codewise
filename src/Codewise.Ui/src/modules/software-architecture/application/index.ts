/**
 * The architecture application layer's public contract: store types only.
 * DTOs and request models are re-exported by the feature surface
 * (`software-architecture/index.ts`), never by this barrel.
 */
export type { ArchitectureDesignStore } from "./stores/architecture-design-logic";

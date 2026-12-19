export interface WorkspaceDto {
  sourceDirectory: string;
  mcpEndpoint: string;
  agentInstruction: string;
}

export interface ModuleDto {
  id: string;
  name: string;
  layers: number;
  boundaries: number;
  componentTypes: number;
  components: number;
}

export interface ArchitectureTotalsDto {
  modules: number;
  layers: number;
  boundaries: number;
  componentTypes: number;
  components: number;
  capabilityTypes: number;
  capabilities: number;
}

export interface ArchitectureDto {
  totals: ArchitectureTotalsDto;
  modules: ModuleDto[];
}

export interface CoverageDto {
  percent: number;
  totalFiles: number;
  controlledFiles: number;
  expectedFiles: number;
  driftedFiles: number;
  unverifiedFiles: number;
  unregisteredFiles: number;
  unmodeledFiles: number;
  ignoredFiles: number;
  ignoreFileExists: boolean;
  ignoreErrorCount: number;
}

/** One row of the source-file conformance report (`GET /api/coverage`). */
export interface SourceFileCoverageDto {
  path: string;
  expected: boolean;
  ignored: boolean;
  status: string | null;
  componentTypeKey: string | null;
  componentTypeName: string | null;
  moduleId: string | null;
  moduleName: string | null;
  layerId: string | null;
  layerName: string | null;
  componentId: string | null;
  componentName: string | null;
  matchesTypePath: boolean | null;
  storedSha256: string | null;
  actualSha256: string | null;
}

/** The per-file coverage report behind the source-files and verify views. */
export interface CoverageReportDto {
  rootDirectory: string;
  ignoreFileExists: boolean;
  ignoreErrors: string[];
  includeIgnored: boolean;
  summary: {
    totalFiles: number;
    expected: number;
    controlled: number;
    drifted: number;
    unverified: number;
    unregistered: number;
    unmodeled: number;
    ignored: number;
    ignoredRegistered: number;
    architectureMismatches: number;
  };
  files: SourceFileCoverageDto[];
}

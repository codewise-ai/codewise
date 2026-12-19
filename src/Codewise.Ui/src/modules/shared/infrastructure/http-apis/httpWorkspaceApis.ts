import type { HttpClient } from "@/modules/shared/infrastructure/http/httpClient";
import type { WorkspaceApis } from "../../application/abstractions/api/workspace-apis";
import type {
  ArchitectureDto,
  CoverageReportDto,
  CoverageDto,
  ModuleDto,
  SourceFileCoverageDto,
  WorkspaceDto,
} from "../../application/model/dtos/workspace";
import { API_ENDPOINTS } from "../constants/API_ENDPOINTS";

interface ArchitectureModuleNode {
  id: string;
  name: string;
  layers?: Array<{
    componentTypes?: Array<{
      components?: Array<{ boundary?: { id: string } | null } | null> | null;
    }>;
  }> | null;
  capabilityTypes?: Array<{ capabilities?: unknown[] | null }> | null;
}

interface ArchitectureResponse {
  data?: {
    modules?: ArchitectureModuleNode[] | null;
    boundaries?: unknown[] | null;
  } | null;
  errors?: unknown[] | null;
}

interface CoverageReportDtoResponse {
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
  files: CoverageEntryResponse[];
}

interface CoverageEntryResponse {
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

export class HttpWorkspaceApis implements WorkspaceApis {
  constructor(private readonly httpClient: HttpClient) {}

  getWorkspace(): Promise<WorkspaceDto> {
    return this.httpClient.get<WorkspaceDto>(API_ENDPOINTS.WORKSPACE);
  }

  async getArchitectureDto(): Promise<ArchitectureDto> {
    const response = await this.httpClient.get<ArchitectureResponse>(
      API_ENDPOINTS.ARCHITECTURE,
    );

    if (response.errors && response.errors.length > 0) {
      throw new Error(response.errors.map((error) => String(error)).join(" "));
    }

    const data = response.data;
    if (!data) {
      throw new Error("The architecture model response was empty.");
    }

    const modules = (data.modules ?? []).map(toModuleDto);

    return {
      totals: {
        modules: modules.length,
        layers: sum(modules, (module) => module.layers),
        boundaries: data.boundaries?.length ?? 0,
        componentTypes: sum(modules, (module) => module.componentTypes),
        components: sum(modules, (module) => module.components),
        capabilityTypes: sum(
          data.modules ?? [],
          (module) => module.capabilityTypes?.length ?? 0,
        ),
        capabilities: sum(data.modules ?? [], (module) =>
          sum(
            module.capabilityTypes ?? [],
            (capabilityType) => capabilityType.capabilities?.length ?? 0,
          ),
        ),
      },
      modules,
    };
  }

  async getCoverage(): Promise<CoverageDto> {
    const report = await this.httpClient.get<CoverageReportDtoResponse>(
      API_ENDPOINTS.COVERAGE,
    );
    const totalFiles = report.summary.totalFiles;
    const controlledFiles = report.summary.controlled;

    return {
      percent:
        totalFiles > 0 ? Math.round((controlledFiles / totalFiles) * 100) : 0,
      totalFiles,
      controlledFiles,
      expectedFiles: report.summary.expected,
      driftedFiles: report.summary.drifted,
      unverifiedFiles: report.summary.unverified,
      unregisteredFiles: report.summary.unregistered,
      unmodeledFiles: report.summary.unmodeled,
      ignoredFiles: report.summary.ignored,
      ignoreFileExists: report.ignoreFileExists,
      ignoreErrorCount: report.ignoreErrors.length,
    };
  }

  async getCoverageReportDto(includeIgnored: boolean): Promise<CoverageReportDto> {
    const report = await this.httpClient.get<CoverageReportDtoResponse>(
      API_ENDPOINTS.COVERAGE,
      { includeIgnored },
    );

    return {
      rootDirectory: report.rootDirectory ?? "",
      ignoreFileExists: report.ignoreFileExists ?? false,
      ignoreErrors: report.ignoreErrors ?? [],
      includeIgnored: report.includeIgnored ?? includeIgnored,
      summary: {
        totalFiles: report.summary?.totalFiles ?? 0,
        expected: report.summary?.expected ?? 0,
        controlled: report.summary?.controlled ?? 0,
        drifted: report.summary?.drifted ?? 0,
        unverified: report.summary?.unverified ?? 0,
        unregistered: report.summary?.unregistered ?? 0,
        unmodeled: report.summary?.unmodeled ?? 0,
        ignored: report.summary?.ignored ?? 0,
        ignoredRegistered: report.summary?.ignoredRegistered ?? 0,
        architectureMismatches:
          report.summary?.architectureMismatches ?? 0,
      },
      files: (report.files ?? []).map(toCoverageEntry),
    };
  }
}

function toCoverageEntry(
  entry: CoverageEntryResponse,
): SourceFileCoverageDto {
  return {
    path: entry.path ?? "",
    expected: entry.expected ?? false,
    ignored: entry.ignored ?? false,
    status: entry.status ?? null,
    componentTypeKey: entry.componentTypeKey ?? null,
    componentTypeName: entry.componentTypeName ?? null,
    moduleId: entry.moduleId ?? null,
    moduleName: entry.moduleName ?? null,
    layerId: entry.layerId ?? null,
    layerName: entry.layerName ?? null,
    componentId: entry.componentId ?? null,
    componentName: entry.componentName ?? null,
    matchesTypePath: entry.matchesTypePath ?? null,
    storedSha256: entry.storedSha256 ?? null,
    actualSha256: entry.actualSha256 ?? null,
  };
}

function toModuleDto(module: ArchitectureModuleNode): ModuleDto {
  const layers = module.layers ?? [];
  const componentTypes = layers.flatMap((layer) => layer.componentTypes ?? []);
  const boundaryIds = new Set<string>();
  for (const componentType of componentTypes) {
    for (const component of componentType.components ?? []) {
      if (component?.boundary?.id) {
        boundaryIds.add(component.boundary.id);
      }
    }
  }

  return {
    id: module.id,
    name: module.name,
    layers: layers.length,
    boundaries: boundaryIds.size,
    componentTypes: componentTypes.length,
    components: sum(
      componentTypes,
      (componentType) => componentType.components?.length ?? 0,
    ),
  };
}

function sum<T>(items: T[], read: (item: T) => number): number {
  return items.reduce((total, item) => total + read(item), 0);
}

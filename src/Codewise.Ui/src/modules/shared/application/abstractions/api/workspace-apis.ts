import type {
  ArchitectureDto,
  CoverageReportDto,
  CoverageDto,
  WorkspaceDto,
} from "../../model/dtos/workspace";

export interface WorkspaceApis {
  getWorkspace(): Promise<WorkspaceDto>;
  getArchitectureDto(): Promise<ArchitectureDto>;
  getCoverage(): Promise<CoverageDto>;
  getCoverageReportDto(includeIgnored: boolean): Promise<CoverageReportDto>;
}

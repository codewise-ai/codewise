import type { WorkspaceApis } from "../../application/abstractions/api/workspace-apis";
import type {
  ArchitectureDto,
  CoverageReportDto,
  CoverageDto,
  WorkspaceDto,
} from "../../application/model/dtos/workspace";
import {
  architectureSummaryFixture,
  coverageFixture,
  coverageReportFixture,
  workspaceFixture,
} from "./fixtures/workspace";

export class InMemoryWorkspaceApis implements WorkspaceApis {
  async getWorkspace(): Promise<WorkspaceDto> {
    return { ...workspaceFixture };
  }

  async getArchitectureDto(): Promise<ArchitectureDto> {
    return {
      totals: { ...architectureSummaryFixture.totals },
      modules: architectureSummaryFixture.modules.map((module) => ({
        ...module,
      })),
    };
  }

  async getCoverage(): Promise<CoverageDto> {
    return { ...coverageFixture };
  }

  async getCoverageReportDto(includeIgnored: boolean): Promise<CoverageReportDto> {
    return {
      ...coverageReportFixture,
      includeIgnored,
      ignoreErrors: [...coverageReportFixture.ignoreErrors],
      summary: { ...coverageReportFixture.summary },
      files: coverageReportFixture.files.map((file) => ({ ...file })),
    };
  }
}

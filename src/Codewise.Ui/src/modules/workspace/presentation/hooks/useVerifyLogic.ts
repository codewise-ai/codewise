import { useEffect } from "react";
import { useStore } from "zustand";
import type { StoreApi } from "zustand/vanilla";

import type { CoverageStore } from "@/modules/shared/application";
import { sourceFilesHref } from "../utils/format";

export interface VerifyCheck {
  id: string;
  label: string;
  description: string;
  ok: boolean;
  href?: string;
}

export function useVerifyLogic(store: StoreApi<CoverageStore>) {
  const state = useStore(store);

  useEffect(() => {
    if (!state.report && !state.loading) {
      void store.getState().load();
    }
  }, [state.report, state.loading, store]);

  const summary = state.report?.summary;
  const checks: VerifyCheck[] = [
    {
      id: "model",
      label: "Model and configuration",
      description:
        "The architecture model loads and passes domain validation.",
      ok: state.report !== null,
    },
    {
      id: "ignore",
      label: "Ignore rules",
      description: state.report?.ignoreFileExists
        ? state.report.ignoreErrors.length === 0
          ? "The ignore file parsed without warnings."
          : `${state.report.ignoreErrors.length} ignore warning(s).`
        : "No ignore file exists in the workspace.",
      ok:
        state.report?.ignoreFileExists === true &&
        state.report.ignoreErrors.length === 0,
      href: sourceFilesHref(),
    },
    {
      id: "paths",
      label: "Path templates",
      description:
        summary && summary.architectureMismatches > 0
          ? `${summary.architectureMismatches} registered paths do not match their type template.`
          : "Every registered path matches its component type template.",
      ok: summary ? summary.architectureMismatches === 0 : false,
      href: sourceFilesHref(),
    },
    {
      id: "hashes",
      label: "Source hashes",
      description: summary
        ? `${summary.drifted} drifted, ${summary.unverified} unverified.`
        : "No report loaded.",
      ok: summary ? summary.drifted === 0 && summary.unverified === 0 : false,
      href: sourceFilesHref("drifted"),
    },
    {
      id: "registered",
      label: "Registered coverage",
      description: summary
        ? `${summary.unregistered} expected files are not registered.`
        : "No report loaded.",
      ok: summary ? summary.unregistered === 0 : false,
      href: sourceFilesHref("unregistered"),
    },
    {
      id: "ignored",
      label: "Ignored registered files",
      description:
        summary && summary.ignoredRegistered > 0
          ? `${summary.ignoredRegistered} registered files are hidden by an ignore rule.`
          : "No registered file is hidden by the ignore policy.",
      ok: summary ? summary.ignoredRegistered === 0 : false,
    },
  ];

  return {
    report: state.report,
    summary,
    checks,
    hasFailures: checks.some((check) => !check.ok),
    coveragePercent:
      summary && summary.totalFiles > 0
        ? Math.round((summary.controlled / summary.totalFiles) * 100)
        : 0,
    loading: state.loading,
    errors: state.errors,
    reload: () => void store.getState().load(),
  };
}

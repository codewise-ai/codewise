import { useState } from "react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
} from "@/modules/shared/presentation/components/ui";
import type { ArchitectureCatalogDto } from "../../../application/model/dtos/architecture-design";

export interface ArchitectureCatalogTemplateProps {
  saving: boolean;
  creationErrors: ApplicationError[] | null;
  onCreate: (architectureId: string, name: string) => Promise<boolean>;
  architectures: ArchitectureCatalogDto[] | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
}

export function ArchitectureCatalogTemplate({
  architectures,
  loading,
  errors,
  onRetry,
  saving,
  creationErrors,
  onCreate,
}: ArchitectureCatalogTemplateProps) {
  const [architectureId, setArchitectureId] = useState("");
  const [name, setName] = useState("");

  return (
    <div className="space-y-4">
      <PageHeader
        title="Architecture"
        description="Standalone architectures: layers, component types and capability types. Modules point at them."
        breadcrumbs={<span>Architecture</span>}
      />

      <form
        className="flex flex-wrap items-end gap-2 rounded-xl border border-line bg-surface p-3"
        onSubmit={(event) => {
          event.preventDefault();
          void onCreate(architectureId.trim(), name.trim()).then((ok) => {
            if (ok) {
              setArchitectureId("");
              setName("");
            }
          });
        }}
      >
        <label className="flex flex-col gap-1 text-[11px] text-muted">
          Architecture id
          <input
            value={architectureId}
            onChange={(event) => setArchitectureId(event.target.value)}
            className="h-8 w-48 rounded-lg border border-line bg-canvas px-2 text-[12px] text-ink"
            placeholder="dotnet-service"
          />
        </label>
        <label className="flex flex-col gap-1 text-[11px] text-muted">
          Name
          <input
            value={name}
            onChange={(event) => setName(event.target.value)}
            className="h-8 w-56 rounded-lg border border-line bg-canvas px-2 text-[12px] text-ink"
            placeholder="Dotnet service"
          />
        </label>
        <button
          type="submit"
          disabled={saving || architectureId.trim() === "" || name.trim() === ""}
          className="h-8 rounded-lg bg-accent px-3 text-[11px] font-semibold text-[color:var(--cw-accent-ink)] disabled:opacity-40"
        >
          {saving ? "Creating…" : "New architecture"}
        </button>
      </form>

      {creationErrors && creationErrors.length > 0 ? (
        <ErrorAlert errors={creationErrors} />
      ) : null}

      {errors && errors.length > 0 ? (
        <ErrorAlert errors={errors} onRetry={onRetry} />
      ) : null}

      {loading && architectures === null ? (
        <LoadingPanel label="Loading architectures" />
      ) : null}

      {architectures !== null && architectures.length === 0 ? (
        <EmptyState
          title="No architectures yet"
          description="A module creates its architecture when it is added."
        />
      ) : null}

      {architectures !== null && architectures.length > 0 ? (
        <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
          {architectures.map((architecture) => {
            const componentTypes = architecture.layers.reduce(
              (total, layer) => total + layer.componentTypes.length,
              0,
            );

            return (
              <article
                key={architecture.id}
                className="rounded-xl border border-line bg-surface p-4"
              >
                <header className="mb-3 flex items-center gap-2">
                  <span className="h-2 w-2 rounded-full bg-accent" />
                  <h2 className="text-sm font-semibold text-ink">
                    <Link
                      to={`/architecture/${encodeURIComponent(architecture.id)}`}
                      className="hover:text-accent"
                    >
                      {architecture.name}
                    </Link>
                  </h2>
                  <span className="ml-auto rounded bg-muted/10 px-1.5 py-0.5 font-mono text-[10px] text-muted">
                    {architecture.id}
                  </span>
                </header>

                <dl className="grid grid-cols-3 gap-2 text-[11px]">
                  <div className="rounded-lg bg-muted/5 p-2">
                    <dt className="text-muted">Layers</dt>
                    <dd className="text-sm font-semibold text-ink">
                      {architecture.layers.length}
                    </dd>
                  </div>
                  <div className="rounded-lg bg-muted/5 p-2">
                    <dt className="text-muted">Component types</dt>
                    <dd className="text-sm font-semibold text-ink">
                      {componentTypes}
                    </dd>
                  </div>
                  <div className="rounded-lg bg-muted/5 p-2">
                    <dt className="text-muted">Capability types</dt>
                    <dd className="text-sm font-semibold text-ink">
                      {architecture.capabilityTypes.length}
                    </dd>
                  </div>
                </dl>

                <div className="mt-3 flex flex-wrap gap-1">
                  {architecture.layers.map((layer) => (
                    <span
                      key={layer.id}
                      className="rounded bg-muted/10 px-1.5 py-0.5 font-mono text-[10px] text-muted"
                    >
                      {layer.id}
                    </span>
                  ))}
                </div>
              </article>
            );
          })}
        </div>
      ) : null}

      <p className="text-[11px] text-muted">
        Modules are arranged in <Link to="/system" className="text-accent">Modules</Link>.
      </p>
    </div>
  );
}

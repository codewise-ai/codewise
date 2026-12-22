import { useState } from "react";
import { GitBranch } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
} from "@/modules/shared/presentation/components/ui";
import type {
  ArchitectureCatalogDto,
  LayerDto,
} from "../../../application/model/dtos/architecture-design";
import type {
  CreateLayerRequest,
  UpdateLayerRequest,
  RenameArchitectureRequest,
} from "../../../application/model/vms/creation";
import { capabilityTypeHref, componentTypeHref, layerHref } from "../../utils/format";
import { CreateDialog } from "@/modules/shared/presentation/components/ui";
import { ComponentTypeTree } from "../organisms/ComponentTypeTree";
import { CreateLayerDialog } from "../organisms/CreateLayerDialog";
import { EditLayerDialog } from "../organisms/EditLayerDialog";
import { RenameArchitectureDialog } from "../organisms/RenameArchitectureDialog";

export interface ArchitectureDetailTemplateProps {
  architecture: ArchitectureCatalogDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  onRetry: () => void;
  creatingLayer: boolean;
  setCreatingLayer: (creating: boolean) => void;
  editingLayer: LayerDto | null;
  setEditingLayerId: (layerId: string | null) => void;
  removingLayer: LayerDto | null;
  setRemovingLayerId: (layerId: string | null) => void;
  renaming: boolean;
  setRenaming: (renaming: boolean) => void;
  renameError: ApplicationError[] | null;
  onRenameArchitecture: (input: RenameArchitectureRequest) => Promise<boolean>;
  saving: boolean;
  layerCreationError: ApplicationError[] | null;
  layerSaveError: ApplicationError[] | null;
  layerDeleteError: ApplicationError[] | null;
  onCreateLayer: (input: CreateLayerRequest) => Promise<boolean>;
  onUpdateLayer: (input: UpdateLayerRequest) => Promise<boolean>;
  onRemoveLayer: () => Promise<boolean>;
}

export function ArchitectureDetailTemplate({
  architecture,
  loading,
  errors,
  onRetry,
  creatingLayer,
  setCreatingLayer,
  editingLayer,
  setEditingLayerId,
  removingLayer,
  setRemovingLayerId,
  renaming,
  setRenaming,
  renameError,
  onRenameArchitecture,
  saving,
  layerCreationError,
  layerSaveError,
  layerDeleteError,
  onCreateLayer,
  onUpdateLayer,
  onRemoveLayer,
}: ArchitectureDetailTemplateProps) {
  const [showTree, setShowTree] = useState(false);

  if (loading && architecture === null) {
    return <LoadingPanel label="Loading architecture" />;
  }

  if (architecture === null) {
    return (
      <EmptyState
        title="Architecture not found"
        description="It may have been removed. Open the catalog to pick another one."
        action={
          <Link
            to="/architecture"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to architectures
          </Link>
        }
      />
    );
  }

  return (
    <div className="space-y-4">
      <PageHeader
        title={architecture.name}
        description={`Architecture ${architecture.id}. Modules point at it; changing it changes every module that uses it.`}
        breadcrumbs={
          <>
            <Link to="/architecture" className="hover:text-ink">
              Architecture
            </Link>
            <span>/</span>
            <span>{architecture.name}</span>
          </>
        }
        actions={
          <div className="flex items-center gap-2">
            <Button size="sm" variant="ghost" onClick={() => setRenaming(true)}>
              Rename
            </Button>
          </div>
        }
      />

      {errors && errors.length > 0 ? (
        <ErrorAlert errors={errors} onRetry={onRetry} />
      ) : null}

      <section
        className={`rounded-xl border border-line bg-panel ${
          showTree ? "overflow-hidden" : "p-4"
        }`}
      >
        {showTree ? (
          <ComponentTypeTree
            architectureId={architecture.id}
            layers={architecture.layers}
            onBack={() => setShowTree(false)}
          />
        ) : (
          <>
            <header className="mb-3 flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-baseline gap-2">
                <h2 className="text-sm font-semibold text-ink">Layers</h2>
                <span className="text-[11px] text-muted">
                  {architecture.layers.length}
                </span>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <Button
                  size="sm"
                  variant="primary"
                  icon={<GitBranch aria-hidden="true" className="size-3.5" />}
                  className="h-[30px] rounded-lg px-2.5 text-[10.5px]"
                  onClick={() => setShowTree(true)}
                >
                  Component type tree
                </Button>
                <Button size="xs" variant="ghost" onClick={() => setCreatingLayer(true)}>
                  + Add layer
                </Button>
              </div>
            </header>

            <table className="w-full text-left text-[12px]">
              <thead className="text-[10px] uppercase tracking-wide text-dim">
                <tr>
                  <th className="py-2">Layer</th>
                  <th className="py-2">Kind</th>
                  <th className="py-2">Component types</th>
                  <th className="py-2 text-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {architecture.layers.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="py-4 text-center text-[11px] text-dim">
                      No layers yet. Add the first one.
                    </td>
                  </tr>
                ) : (
                  architecture.layers.map((layer) => (
                    <tr key={layer.id} className="border-t border-line">
                      <td className="py-2 font-medium text-ink">
                        <Link
                          to={layerHref(architecture.id, layer.id)}
                          className="hover:text-accent"
                        >
                          {layer.name}
                        </Link>
                        <span className="ml-1.5 font-mono text-[9.5px] text-dim">
                          {layer.id}
                        </span>
                      </td>
                      <td className="py-2">
                        <span className="rounded bg-muted/10 px-1.5 py-0.5 text-[10px] text-muted">
                          {layer.kind}
                        </span>
                      </td>
                      <td className="py-2">
                        <div className="flex flex-wrap gap-1">
                          {layer.componentTypes.length === 0 ? (
                            <span className="text-muted">—</span>
                          ) : (
                            layer.componentTypes.map((type) => (
                              <Link
                                key={type.id}
                                to={componentTypeHref(
                                  architecture.id,
                                  layer.id,
                                  type.id,
                                )}
                                className="rounded bg-muted/10 px-1.5 py-0.5 font-mono text-[10px] text-muted hover:text-ink"
                              >
                                {type.id}
                              </Link>
                            ))
                          )}
                        </div>
                      </td>
                      <td className="py-2 text-right">
                        <div className="flex justify-end gap-1">
                          <button
                            type="button"
                            onClick={() => setEditingLayerId(layer.id)}
                            className="rounded-md px-1.5 py-0.5 text-[10px] font-semibold text-brand transition hover:bg-soft"
                          >
                            Edit
                          </button>
                          <button
                            type="button"
                            onClick={() => setRemovingLayerId(layer.id)}
                            className="rounded-md px-1.5 py-0.5 text-[10px] font-semibold text-danger transition hover:bg-danger/10"
                          >
                            Delete
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </>
        )}
      </section>

      <section className="rounded-xl border border-line bg-panel p-4">
        <header className="mb-3 flex items-center justify-between">
          <h2 className="text-sm font-semibold text-ink">
            <Link
              to={capabilityTypeHref(architecture.id, "")}
              onClick={(e) => e.preventDefault()}
              className="text-ink"
            >
              Capability types
            </Link>
          </h2>
          <span className="text-[11px] text-muted">
            {architecture.capabilityTypes.length}
          </span>
        </header>
        <div className="flex flex-wrap gap-1">
          {architecture.capabilityTypes.length === 0 ? (
            <span className="text-[11px] text-muted">None declared.</span>
          ) : (
            architecture.capabilityTypes.map((type) => (
              <Link
                key={type.id}
                to={capabilityTypeHref(architecture.id, type.id)}
                className="rounded bg-muted/10 px-1.5 py-0.5 font-mono text-[10px] text-muted hover:text-ink"
              >
                {type.id}
              </Link>
            ))
          )}
        </div>
      </section>

      {renaming ? (
        <RenameArchitectureDialog
          architectureId={architecture.id}
          initialName={architecture.name}
          onClose={() => setRenaming(false)}
          saving={saving}
          errors={renameError}
          onSubmit={onRenameArchitecture}
        />
      ) : null}

      {creatingLayer ? (
        <CreateLayerDialog
          onClose={() => setCreatingLayer(false)}
          saving={saving}
          errors={layerCreationError}
          onSubmit={onCreateLayer}
        />
      ) : null}

      {editingLayer ? (
        <EditLayerDialog
          layer={editingLayer}
          siblings={architecture.layers}
          onClose={() => setEditingLayerId(null)}
          saving={saving}
          errors={layerSaveError}
          onSubmit={onUpdateLayer}
        />
      ) : null}

      {removingLayer ? (
        <CreateDialog
          title={`Delete layer ${removingLayer.id}`}
          description="The layer is removed from the architecture. A layer with component types cannot be deleted."
          onClose={() => setRemovingLayerId(null)}
          errors={layerDeleteError}
          errorTitle="Could not delete the layer"
        >
          <div className="flex gap-2">
            <Button
              size="sm"
              variant="error"
              loading={saving}
              onClick={() => void onRemoveLayer()}
            >
              Delete layer
            </Button>
            <Button
              size="sm"
              variant="outline"
              onClick={() => setRemovingLayerId(null)}
            >
              Cancel
            </Button>
          </div>
        </CreateDialog>
      ) : null}
    </div>
  );
}
